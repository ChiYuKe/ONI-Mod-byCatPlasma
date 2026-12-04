#region

using System;
using System.Collections.Generic;
using CatUtilLib;
using HarmonyLib;
using KSerialization;
using STRINGS;
using UnityEngine;
using Random = UnityEngine.Random;

#endregion

namespace BetterReef;

[SerializationConfig(MemberSerialization.OptIn)]
public class ReefGeyserRandomizer : KMonoBehaviour, IGameObjectEffectDescriptor, ISim1000ms
{
    private BreathingGeyser.Instance smi;
    private readonly BreathingGeyser.Def def = new();

    [Serialize]
    private readonly Dictionary<NeedRoll, float> roll = new();

    [MyCmpAdd]
    private UserNameable nameable;
    private SchedulerHandle retryHandle;
    private Storage storage;
    private ElementConsumer elementConsumer;

    private float yearLength,
        amplitude,
        remainingCapacity;
    private Element lastInhaleElement = ElementLoader.FindElementByHash(SimHashes.Water),
        lastExhaleElement = ElementLoader.FindElementByHash(SimHashes.Water);

    private static readonly float _amplitude = 0.3f;
    private static readonly int _count = Enum.GetValues<NeedRoll>().Length;
    public static Dictionary<WorldContainer, WorldData> _worldData { get; } = new();
    private int cellChangeHandlerId;
    private static readonly Action<object, object> OnCellChange = (o, _) =>
        ((ReefGeyserRandomizer)o).RefreshAmplitude();

    protected override void OnSpawn()
    {
        base.OnSpawn();
        Init();
        GenerateName();
    }

    protected override void OnCleanUp()
    {
        retryHandle.ClearScheduler();
        gameObject.GetComponent<ElementConsumer>().OnElementConsumedStored -= GetLastInhaleElement;
        Unsubscribe(ref cellChangeHandlerId);
        base.OnCleanUp();
    }

    private static WorldData AddOrGetWorldData(GameObject go)
    {
        WorldContainer world = go.GetMyWorld();
        if (world == null)
            return new(_amplitude, float.NegativeInfinity, float.NegativeInfinity);

        if (_worldData.TryGetValue(world, out WorldData worldData))
            return worldData;

        if (
            world.IsModuleInterior
            || world.HasTag(TagManager.Create("RTB_isSpaceStationInteriorWorld"))
        )
        {
            _worldData.Add(world, new(_amplitude, float.NegativeInfinity, float.NegativeInfinity));
            return _worldData.GetValueSafe(world);
        }

        int worldSeed = SaveLoader.Instance.clusterDetailSave.globalWorldSeed,
            q = go.GetMyWorldLocation().Q,
            r = go.GetMyWorldLocation().R,
            dist = Mathf.Max(Mathf.Abs(q), Mathf.Abs(r));
        worldData = new(
            RandomUtils.Resample(
                RandomUtils.RollFloat(worldSeed + q + r + dist + world.id),
                0.1f,
                0.5f
            ),
            world.maximumBounds.y,
            world.minimumBounds.y
        );
        _worldData.Add(world, worldData);
        return worldData;
    }

    public record WorldData(float WorldAmplitude, float WorldTop, float WorldBottom);

    private void Init()
    {
        if (!roll.ContainsKey(NeedRoll.Capacity))
        {
            float[] roll = RandomUtils.RollFloats(gameObject, 0f, 1f, _count);
            foreach (NeedRoll needRoll in Enum.GetValues<NeedRoll>())
            {
                if (needRoll is NeedRoll.InhalePhaseOffset or NeedRoll.ExhalePhaseOffset)
                {
                    this.roll.Add(needRoll, 2 * roll[(int)needRoll] * Mathf.PI);
                    continue;
                }

                if (needRoll is NeedRoll.AmplitudeFactor)
                {
                    this.roll.Add(
                        needRoll,
                        RandomUtils.Resample(
                            roll[(int)needRoll],
                            GetMin(needRoll),
                            GetMax(needRoll),
                            60f
                        )
                    );
                    continue;
                }
                this.roll.Add(
                    needRoll,
                    RandomUtils.Resample(roll[(int)needRoll], GetMin(needRoll), GetMax(needRoll))
                );
            }
        }

        if (!TryGetTarget(out storage, out elementConsumer, out smi))
        {
            smi = null;
            ScheduledRetry();
            return;
        }

        remainingCapacity = roll.GetValueSafe(NeedRoll.Capacity);
        storage.capacityKg = roll.GetValueSafe(NeedRoll.Capacity) * 1000f;
        elementConsumer.capacityKG = roll.GetValueSafe(NeedRoll.Capacity) * 1000f;
        def.inhaleRate = roll.GetValueSafe(NeedRoll.Inhale);
        def.exhaleRate = roll.GetValueSafe(NeedRoll.Exhale);
        smi.def = def;

        yearLength = roll.GetValueSafe(NeedRoll.Cycle);
        RefreshAmplitude();
        elementConsumer.OnElementConsumedStored += GetLastInhaleElement;
        cellChangeHandlerId = Subscribe((int)GameHashes.CellChanged, OnCellChange, this);
    }

    private bool TryGetTarget(
        out Storage storage,
        out ElementConsumer elementConsumer,
        out BreathingGeyser.Instance smi
    )
    {
        storage = GetComponent<Storage>();
        elementConsumer = GetComponent<ElementConsumer>();
        smi = gameObject.GetSMI<BreathingGeyser.Instance>();
        return storage != null && elementConsumer != null && smi != null;
    }

    private void RefreshAmplitude()
    {
        WorldData worldData = AddOrGetWorldData(gameObject);
        if (float.IsNegativeInfinity(worldData.WorldTop))
        {
            amplitude = worldData.WorldAmplitude;
            return;
        }
        Grid.PosToXY(gameObject.transform.position, out _, out int y);
        float normalizedDistance =
            (worldData.WorldTop - y) / (worldData.WorldTop - worldData.WorldBottom);
        amplitude =
            roll.GetValueSafe(NeedRoll.AmplitudeFactor)
            * worldData.WorldAmplitude
            / (1f + 4 * MathUtils.Square(normalizedDistance));
    }

    public void Sim1000ms(float dt)
    {
        if (smi == null)
            return;
        float exhaleMul = 1f,
            inhaleMul = 1f;
        if (Config.Instance.EnablePeriodicTides)
        {
            float currentTime = GameClock.Instance.GetTime(),
                phase = 2 * Mathf.PI * (currentTime % yearLength) / yearLength;
            exhaleMul =
                1f + amplitude * Mathf.Sin(phase + roll.GetValueSafe(NeedRoll.ExhalePhaseOffset));
            inhaleMul =
                1f - amplitude * Mathf.Sin(phase + roll.GetValueSafe(NeedRoll.InhalePhaseOffset));
        }

        if (smi.IsExhaling)
        {
            def.exhaleRate =
                roll.GetValueSafe(NeedRoll.Exhale)
                * (
                    smi.IsStorageEmpty
                        ? 1f
                        : (smi.GetStoredElementTag() ?? lastExhaleElement).maxMass / 1000f
                )
                * exhaleMul;
            KSelectable selectable = GetComponent<KSelectable>();
            StatusItemCategory main = Db.Get().StatusItemCategories.Main;
            if (selectable.GetStatusItem(main).data is Tuple<Element, float> tuple)
            {
                tuple.first = smi.GetStoredElementTag() ?? lastExhaleElement;
                tuple.second = def.exhaleRate;
            }
            lastExhaleElement = smi.GetStoredElementTag() ?? lastExhaleElement;

            def.inhaleRate = roll.GetValueSafe(NeedRoll.Inhale) * inhaleMul;
            lastInhaleElement = ElementLoader.FindElementByHash(SimHashes.Water);
        }
        if (smi.IsInsideState(smi.sm.active.inhale.loop))
        {
            def.inhaleRate =
                roll.GetValueSafe(NeedRoll.Inhale) * (lastInhaleElement.maxMass / 1000) * inhaleMul;
            elementConsumer.consumptionRate = def.inhaleRate;
            elementConsumer.RefreshConsumptionRate();

            def.exhaleRate = roll.GetValueSafe(NeedRoll.Exhale) * exhaleMul;
        }

        float remainVolume = roll.GetValueSafe(NeedRoll.Capacity);
        foreach (GameObject item in storage.items)
        {
            float maxMass = item.GetComponent<PrimaryElement>().Element.maxMass;
            float mass = item.GetComponent<PrimaryElement>().Mass;
            remainVolume -= mass / maxMass;
        }
        remainingCapacity = Mathf.Max(remainVolume, 0f);
    }

    private void GetLastInhaleElement(Sim.ConsumedMassInfo info)
    {
        lastInhaleElement = ElementLoader.elements[info.removedElemIdx];
    }

    public bool IsVolumeFull()
    {
        float remainVolume = roll.GetValueSafe(NeedRoll.Capacity);
        foreach (GameObject item in storage.items)
        {
            float maxMass = item.GetComponent<PrimaryElement>().Element.maxMass;
            float mass = item.GetComponent<PrimaryElement>().Mass;
            remainVolume -= mass / maxMass;
        }

        return remainVolume <= 0f;
    }

    private void GenerateName()
    {
        if (
            nameable.savedName
            != Strings.Get(new StringKey("STRINGS.CREATURES.SPECIES.GEYSER.SMALLREEFGEYSER.NAME"))
        )
            return;
        string[] firstTwoAll = NAMEGEN.GEYSER_IDS.IDs.ToString().Split('\n');
        string firstTwo = firstTwoAll[Random.Range(1, firstTwoAll.Length)];
        nameable.SetName(
            UI.FormatAsLink(
                string.Concat(
                    UI.StripLinkFormatting(gameObject.GetProperName()),
                    " ",
                    firstTwo,
                    "-",
                    Random.Range(0, 10).ToString()
                ),
                "SMALLREEFGEYSER"
            )
        );
    }

    public void CollectDescriptors(GameObject go, List<Descriptor> descriptors)
    {
        if (Config.Instance.EnablePeriodicTides)
        {
            descriptors.Add(
                new(
                    STRINGS
                        .UI.BUILDINGEFFECTS.TIDAL_SPRING.TIDAL_INRATE.Replace(
                            "{MIN}",
                            GameUtil.GetFormattedMass(
                                roll.GetValueSafe(NeedRoll.Inhale) * (1f - amplitude),
                                GameUtil.TimeSlice.PerSecond,
                                includeSuffix: false
                            )
                        )
                        .Replace(
                            "{MAX}",
                            GameUtil.GetFormattedMass(
                                roll.GetValueSafe(NeedRoll.Inhale) * (1f + amplitude),
                                GameUtil.TimeSlice.PerSecond
                            )
                        )
                        .Replace(
                            "{AVG}",
                            GameUtil.GetFormattedMass(
                                roll.GetValueSafe(NeedRoll.Inhale),
                                GameUtil.TimeSlice.PerSecond
                            )
                        ),
                    STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_SHARED_INRATE_TOOLTIP
                        + "\n\n"
                        + STRINGS
                            .UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_INRATE_TOOLTIP.Replace(
                                "{MIN}",
                                GameUtil.GetFormattedMass(
                                    roll.GetValueSafe(NeedRoll.Inhale) * (1f - amplitude),
                                    GameUtil.TimeSlice.PerSecond,
                                    includeSuffix: false
                                )
                            )
                            .Replace(
                                "{MAX}",
                                GameUtil.GetFormattedMass(
                                    roll.GetValueSafe(NeedRoll.Inhale) * (1f + amplitude),
                                    GameUtil.TimeSlice.PerSecond
                                )
                            )
                            .Replace(
                                "{AVG}",
                                GameUtil.GetFormattedMass(
                                    roll.GetValueSafe(NeedRoll.Inhale),
                                    GameUtil.TimeSlice.PerSecond
                                )
                            )
                )
            );
            descriptors.Add(
                new(
                    STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TIDAL_CUR_INRATE.Replace(
                        "{RATE}",
                        GameUtil.GetFormattedMass(
                            smi.IsInsideState(smi.sm.active.inhale.loop) ? def.inhaleRate : 0f,
                            GameUtil.TimeSlice.PerSecond,
                            GameUtil.MetricMassFormat.Kilogram
                        )
                    ),
                    smi.IsInsideState(smi.sm.active.inhale.loop)
                        ? STRINGS
                            .UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_CUR_INRATE_TOOLTIP.Replace(
                                "{RATE}",
                                GameUtil.GetFormattedMass(
                                    def.inhaleRate,
                                    GameUtil.TimeSlice.PerSecond
                                )
                            )
                            .Replace("{ELEMENT}", lastInhaleElement.tag.ProperName())
                        : STRINGS
                            .UI
                            .BUILDINGEFFECTS
                            .TIDAL_SPRING
                            .TOOLTIP
                            .TIDAL_CUR_NO_INRATE_TOOLTIP
                )
            );

            descriptors.Add(
                new(
                    STRINGS
                        .UI.BUILDINGEFFECTS.TIDAL_SPRING.TIDAL_EXRATE.Replace(
                            "{MIN}",
                            GameUtil.GetFormattedMass(
                                roll.GetValueSafe(NeedRoll.Exhale) * (1f - amplitude),
                                GameUtil.TimeSlice.PerSecond,
                                includeSuffix: false
                            )
                        )
                        .Replace(
                            "{MAX}",
                            GameUtil.GetFormattedMass(
                                roll.GetValueSafe(NeedRoll.Exhale) * (1f + amplitude),
                                GameUtil.TimeSlice.PerSecond
                            )
                        )
                        .Replace(
                            "{AVG}",
                            GameUtil.GetFormattedMass(
                                roll.GetValueSafe(NeedRoll.Exhale),
                                GameUtil.TimeSlice.PerSecond
                            )
                        ),
                    STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_SHARED_INRATE_TOOLTIP
                        + "\n\n"
                        + STRINGS
                            .UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_EXRATE_TOOLTIP.Replace(
                                "{MIN}",
                                GameUtil.GetFormattedMass(
                                    roll.GetValueSafe(NeedRoll.Exhale) * (1f - amplitude),
                                    GameUtil.TimeSlice.PerSecond,
                                    includeSuffix: false
                                )
                            )
                            .Replace(
                                "{MAX}",
                                GameUtil.GetFormattedMass(
                                    roll.GetValueSafe(NeedRoll.Exhale) * (1f + amplitude),
                                    GameUtil.TimeSlice.PerSecond
                                )
                            )
                            .Replace(
                                "{AVG}",
                                GameUtil.GetFormattedMass(
                                    roll.GetValueSafe(NeedRoll.Exhale),
                                    GameUtil.TimeSlice.PerSecond
                                )
                            )
                )
            );
            descriptors.Add(
                new(
                    STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TIDAL_CUR_EXRATE.Replace(
                        "{RATE}",
                        GameUtil.GetFormattedMass(
                            smi.IsExhaling ? def.exhaleRate : 0f,
                            GameUtil.TimeSlice.PerSecond,
                            GameUtil.MetricMassFormat.Kilogram
                        )
                    ),
                    smi.IsExhaling
                        ? STRINGS
                            .UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_CUR_EXRATE_TOOLTIP.Replace(
                                "{RATE}",
                                GameUtil.GetFormattedMass(
                                    def.exhaleRate,
                                    GameUtil.TimeSlice.PerSecond
                                )
                            )
                            .Replace(
                                "{ELEMENT}",
                                smi.GetStoredElementTag()?.tag.ProperName() == null
                                    ? lastExhaleElement.tag.ProperName()
                                    : smi.GetStoredElementTag().tag.ProperName()
                            )
                        : STRINGS
                            .UI
                            .BUILDINGEFFECTS
                            .TIDAL_SPRING
                            .TOOLTIP
                            .TIDAL_CUR_NO_EXRATE_TOOLTIP
                )
            );
        }
        else
        {
            descriptors.Add(
                new(
                    STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TIDAL_NOM_INRATE.Replace(
                        "{RATE}",
                        GameUtil.GetFormattedMass(
                            roll.GetValueSafe(NeedRoll.Inhale),
                            GameUtil.TimeSlice.PerSecond
                        )
                    ),
                    STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_SHARED_INRATE_TOOLTIP
                        + "\n\n"
                        + STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_NOM_INRATE_TOOLTIP.Replace(
                            "{RATE}",
                            GameUtil.GetFormattedMass(
                                roll.GetValueSafe(NeedRoll.Inhale),
                                GameUtil.TimeSlice.PerSecond
                            )
                        )
                )
            );
            descriptors.Add(
                new(
                    STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TIDAL_NOM_EXRATE.Replace(
                        "{RATE}",
                        GameUtil.GetFormattedMass(
                            roll.GetValueSafe(NeedRoll.Exhale),
                            GameUtil.TimeSlice.PerSecond
                        )
                    ),
                    STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_SHARED_EXRATE_TOOLTIP
                        + "\n\n"
                        + STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_NOM_EXRATE_TOOLTIP.Replace(
                            "{RATE}",
                            GameUtil.GetFormattedMass(
                                roll.GetValueSafe(NeedRoll.Exhale),
                                GameUtil.TimeSlice.PerSecond
                            )
                        )
                )
            );
        }

        descriptors.Add(
            new(
                STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TIDAL_MAX_STORAGE.Replace(
                    "{CAPACITY}",
                    GameUtil.GetFormattedMass(
                        roll.GetValueSafe(NeedRoll.Capacity),
                        includeSuffix: false
                    )
                ),
                STRINGS
                    .UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_MAX_STORAGE_TOOLTIP.Replace(
                        "{CAPACITY}",
                        GameUtil.GetFormattedMass(
                            roll.GetValueSafe(NeedRoll.Capacity),
                            includeSuffix: false
                        )
                    )
                    .Replace(
                        "{MASS}",
                        GameUtil.GetFormattedMass(roll.GetValueSafe(NeedRoll.Capacity) * 1000f)
                    )
            )
        );
        descriptors.Add(
            new(
                STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TIDAL_RMN_STORAGE.Replace(
                    "{CAPACITY}",
                    GameUtil.GetFormattedMass(
                        remainingCapacity,
                        includeSuffix: false,
                        massFormat: GameUtil.MetricMassFormat.Kilogram
                    )
                ),
                STRINGS.UI.BUILDINGEFFECTS.TIDAL_SPRING.TOOLTIP.TIDAL_RMN_STORAGE_TOOLTIP
            )
        );

        if (ModEntry.IsDebug)
            descriptors.Add(
                new(
                    $"潮汐率：{amplitude / (roll.GetValueSafe(NeedRoll.AmplitudeFactor) * AddOrGetWorldData(gameObject).WorldAmplitude)}",
                    ""
                )
            );
    }

    private void ScheduledRetry()
    {
        if (retryHandle.IsValid || GameScheduler.Instance == null)
            return;

        retryHandle = GameScheduler.Instance.ScheduleNextFrame(nameof(Init), _ =>
        {
            retryHandle = default;
            if (this != null)
                Init();
        });
    }

    private enum NeedRoll
    {
        Inhale,
        Exhale,
        Capacity,
        InhalePhaseOffset,
        ExhalePhaseOffset,
        Cycle,
        AmplitudeFactor,
    }

    private static float GetMin(NeedRoll needRoll) =>
        needRoll switch
        {
            NeedRoll.Inhale => 300f,
            NeedRoll.Exhale => 100f,
            NeedRoll.Capacity => 10f,
            NeedRoll.Cycle => 9000f,
            NeedRoll.AmplitudeFactor => 0.5f,
        };

    private static float GetMax(NeedRoll needRoll) =>
        needRoll switch
        {
            NeedRoll.Inhale => 700f,
            NeedRoll.Exhale => 250f,
            NeedRoll.Capacity => 20f,
            NeedRoll.Cycle => 27000f,
            NeedRoll.AmplitudeFactor => 1.5f,
        };
}

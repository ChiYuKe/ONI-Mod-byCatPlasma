#region

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using CatUtilLib;
using Database;
using KSerialization;
using STRINGS;
using UnityEngine;
using Random = UnityEngine.Random;

#endregion

namespace BetterReef;

[SerializationConfig(MemberSerialization.OptIn)]
public class UnderwaterVentRandomizer : KMonoBehaviour, IGameObjectEffectDescriptor, ISim1000ms
{
    [Serialize]
    private float bubbleMultiplier = -1f;

    [Serialize]
    private float buildupMultiplier = -1f;

    [Serialize]
    private float solidMultiplier = -1f;

    [Serialize]
    private int fissureSetIdx = -1;

    [Serialize]
    private int solidSetIdx = -1;

    private RandomSets.FissureSet fissureSet;
    private RandomSets.SolidSet solidSet;
    private readonly UnderwaterVent.Def def = new();

    private const float MinMultiplier = 0.5f;
    private const float MaxMultiplier = 1.5f;

    [MyCmpAdd]
    private UserNameable nameable;
    private SchedulerHandle retryHandler;
    private UnderwaterVent.Instance smi;

    private readonly List<int> cells = new();

    public float GetEmittingRate() => smi.def.data.BubbleMassRate;

    public SimHashes GetEmittingElement() => smi.def.data.BubbleElement;

    public float GetBuildupDuration() => smi.def.data.BuildUpDuration;

    public float GetSolidMass() => smi.def.data.SolidMass;

    public SimHashes GetSolidElement() => smi.def.data.SolidElement;

    public RandomSets.SolidSet GetSolidSet() => fissureSet.solidSetIdx[solidSetIdx];

    public RandomSets.FissureSet GetFissureSet() => fissureSet;

    public List<int> GetCells() => cells;

    protected override void OnSpawn()
    {
        base.OnSpawn();
        // LogUtil.Debug($"ElementID: {SimHashes.Sulfur.ToString()}");
        smi = gameObject.GetSMI<UnderwaterVent.Instance>();
        def.data = smi.def.data;
        smi.def = def;
        foreach (CellOffset offset in gameObject.GetComponent<OccupyArea>().OccupiedCellsOffsets)
        {
            int cell = Grid.OffsetCell(Grid.PosToCell(gameObject), offset);
            if (!Grid.IsValidCell(cell))
                continue;
            cells.Add(Grid.OffsetCell(Grid.PosToCell(gameObject), offset));
        }
        FirstInit();
        if (fissureSetIdx == -1 || solidSetIdx == -1)
            return;
        Init();
        InitMultiplier();
        GenerateName();
    }

    protected override void OnCleanUp()
    {
        retryHandler.ClearScheduler();
        base.OnCleanUp();
    }

    private void FirstInit()
    {
        if (
            (fissureSetIdx != -1 && solidSetIdx != -1)
            || SaveLoader.Instance == null
            || SaveLoader.Instance.clusterDetailSave == null
        )
        {
            ScheduledRetry();
            return;
        }

        float randomResult = RandomUtils.RollFloat(
            gameObject,
            0f,
            RandomSets.FissureSet.weightPrefixSum
        );

        (fissureSet, fissureSetIdx) = RandomUtils.RollPrefixSum(
            RandomSets.FissureSet.fissureSetIdx,
            RandomSets.FissureSet.fissureSets,
            randomResult
        );
        (solidSet, solidSetIdx) = RandomUtils.RollPrefixSum(
            fissureSet.solidSetIdx,
            fissureSet.solidSets,
            RandomUtils.RollRealFloat(0, fissureSet.solidPrefixSum)
        );
    }

    private void Init()
    {
        fissureSet = RandomSets.FissureSet.fissureSetIdx[fissureSetIdx];
        solidSet = fissureSet.solidSetIdx[solidSetIdx];

        RandomSets.ModifyData(ref def.data, fissureSet, solidSetIdx);
    }

    private void UpdateSolidMultiplier()
    {
        Element stdGas = ElementLoader.FindElementByHash(SimHashes.Methane),
            gas = ElementLoader.FindElementByHash(def.data.BubbleElement),
            stdSolid = ElementLoader.FindElementByHash(SimHashes.Sulfur),
            solid = ElementLoader.FindElementByHash(def.data.SolidElement);
        RandomSets.GasSet stdGasSet = RandomSets.GasSet.Methane;

        float stdImpulse = stdGasSet.Rate * Mathf.Sqrt(stdGas.specificHeatCapacity);
        float impulse =
            def.data.BubbleMassRate
            * Mathf.Sqrt(gas.specificHeatCapacity)
            * Mathf.Pow(def.data.BubbleTemp / stdGasSet.Temperature, 0.3f)
            * Mathf.Pow(gas.thermalConductivity / stdGas.thermalConductivity, 0.25f)
            * Mathf.Pow(stdGas.molarMass / gas.molarMass, 0.15f);

        buildupMultiplier =
            Mathf.Pow(stdImpulse / impulse, 0.3f)
            * Mathf.Pow(((float)solid.hardness + 1) / ((float)stdSolid.hardness + 1), 0.2f)
            * Mathf.Pow(solid.specificHeatCapacity / stdSolid.specificHeatCapacity, 0.1f);

        def.data.BuildUpDuration = buildupMultiplier * fissureSet.solidSetIdx[solidSetIdx].Duration;
    }

    private void InitMultiplier()
    {
        if (bubbleMultiplier < 0 || solidMultiplier < 0)
            (_, bubbleMultiplier, solidMultiplier) = RandomUtils.RollFloats(
                gameObject,
                MinMultiplier,
                MaxMultiplier,
                3
            );
        def.data.BubbleMassRate *= bubbleMultiplier;
        def.data.SolidMass *= solidMultiplier;

        UpdateSolidMultiplier();
    }

    private void GenerateName()
    {
        if (
            nameable.savedName
            != Strings.Get(new StringKey("STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.NAME"))
        )
            return;
        string[] firstTwoAll = NAMEGEN.GEYSER_IDS.IDs.ToString().Split('\n');
        string firstTwo = firstTwoAll[Random.Range(1, firstTwoAll.Length)];
        nameable.SetName(
            UI.FormatAsLink(
                $"{fissureSet.name} {firstTwo}-{RandomUtils.RollRealInt(0, 10)}",
                "UNDERWATERVENT"
            )
        );
    }

    public void Sim1000ms(float dt)
    {
        if (!smi.IsSubmerged || smi.IsBlocked || smi.IsEntombed)
            return;

        List<float> mass = new(),
            thermalConductivity = new(),
            minVerticalFlow = new();
        Dictionary<float, float> molarMass = new(),
            temperature = new();
        int liquidCellCount = 0;

        foreach (int cell in cells)
        {
            Element element = Grid.Element[cell];
            if (!element.IsLiquid)
                continue;
            liquidCellCount++;

            mass.Add(Grid.Mass[cell]);
            if (!molarMass.TryAdd(element.molarMass, Grid.Mass[cell]))
                molarMass[element.molarMass] += Grid.Mass[cell];
            thermalConductivity.Add(element.thermalConductivity);
            if (
                !temperature.TryAdd(
                    Grid.Temperature[cell] / element.defaultValues.temperature,
                    Grid.Mass[cell]
                )
            )
                temperature[Grid.Temperature[cell] / element.defaultValues.temperature] +=
                    Grid.Mass[cell];
            minVerticalFlow.Add(element.minVerticalFlow);
        }

        UpdateGasRate(
            MathUtils.ArithmeticAverage(mass),
            MathUtils.WeightedAverage(molarMass),
            MathUtils.HarmonicAverage(thermalConductivity),
            MathUtils.ArithmeticAverage(minVerticalFlow),
            liquidCellCount
        );
        UpdateSolidMultiplier();
    }

    private void UpdateGasRate(
        float mass,
        float molarMass,
        float thermalConductivity,
        float minVerticalFlow,
        int liquidCellCount
    )
    {
        float hydraulicPressure = GetHydraulicPressure(
            mass,
            molarMass,
            thermalConductivity,
            minVerticalFlow,
            liquidCellCount
        );

        float pushThresh =
            fissureSet.gasSet.Temperature
            / ElementLoader.FindElementByHash(fissureSet.gasSet.Element).lowTemp
            * Mathf.Sqrt(ElementLoader.FindElementByHash(fissureSet.gasSet.Element).molarMass);
        float stdPushThresh =
            RandomSets.GasSet.Methane.Temperature
            / ElementLoader.FindElementByHash(SimHashes.Methane).lowTemp
            * Mathf.Sqrt(ElementLoader.FindElementByHash(SimHashes.Methane).molarMass);

        float actualMultiplier =
            Mathf.Pow(hydraulicPressure, 0.4f)
            * Mathf.Pow(stdPushThresh / pushThresh, 0.3f)
            * Mathf.Pow(
                ElementLoader.FindElementByHash(SimHashes.Methane).molarMass
                    / ElementLoader.FindElementByHash(fissureSet.gasSet.Element).molarMass,
                0.15f
            );

        def.data.BubbleMassRate = fissureSet.gasSet.Rate * bubbleMultiplier * actualMultiplier;
    }

    public float GetHydraulicPressure(
        float mass,
        float molarMass,
        float thermalConductivity,
        float minVerticalFlow,
        int liquidCellCount
    )
    {
        Element water = ElementLoader.FindElementByHash(SimHashes.Water);
        Dictionary<float, float> temperatureList = new();
        foreach (int cell in cells)
        {
            Element element = Grid.Element[cell];
            if (!element.IsLiquid)
            {
                temperatureList.TryAdd(0f, 0f);
                continue;
            }
            float temperature = Grid.Temperature[cell],
                cellMass = Grid.Mass[cell];
            if (!temperatureList.TryAdd(temperature / element.defaultValues.temperature, cellMass))
                temperatureList[temperature / element.defaultValues.temperature] += cellMass;
        }
        return Mathf.Log(mass / water.maxMass + 1)
            / Mathf.Log(2f)
            * Mathf.Pow(molarMass / water.molarMass, 0.3f)
            * Mathf.Pow(thermalConductivity / water.thermalConductivity, 0.1f)
            * Mathf.Pow(MathUtils.WeightedAverage(temperatureList), 0.2f)
            * Mathf.Pow(water.minVerticalFlow / minVerticalFlow, 0.2f)
            * ((float)liquidCellCount / cells.Count);
    }

    public void UpdateSolidSet(ref UnderwaterVent.Data data)
    {
        (solidSet, solidSetIdx) = RandomUtils.RollPrefixSum(
            fissureSet.solidSetIdx,
            fissureSet.solidSets,
            RandomUtils.RollRealFloat(0, fissureSet.solidPrefixSum)
        );
        RandomSets.ModifyData(ref data, solidSet);
        data.SolidMass *= solidMultiplier;
        UpdateSolidMultiplier();
    }

    public void CollectDescriptors(GameObject go, List<Descriptor> descriptors)
    {
        StringBuilder head = new();
        head.Append("● ")
            .Append(STRINGS.UI.BUILDINGEFFECTS.UWATERVENT.UWATERVENT_BUILDUP_HEAD_ELEMENT)
            .Append("<pos=39%>|<pos=41%>")
            .Append(STRINGS.UI.BUILDINGEFFECTS.UWATERVENT.UWATERVENT_BUILDUP_HEAD_MASS)
            .Append("<pos=65%>|<pos=67%>")
            .Append(STRINGS.UI.BUILDINGEFFECTS.UWATERVENT.UWATERVENT_BUILDUP_HEAD_CYCLE);
        descriptors.Add(new(head.ToString(), ""));

        foreach (RandomSets.SolidSet solidSet in fissureSet.solidSetIdx)
        {
            StringBuilder text = new(),
                tooltip = new();
            bool isCurrent = solidSet.Element == this.solidSet.Element,
                isHeated = solidSet.Temperature >= 773.15f,
                isSeriousHeated = solidSet.Temperature >= 2273.15f;
            string heatSign =
                isSeriousHeated ? "<color=red>[ ! ]</color>"
                : isHeated ? "<color=orange>[ ! ]</color>"
                : "";
            text.Append(isCurrent ? $"● {UI.PRE_KEYWORD}" : "○ ")
                .Append(ElementLoader.FindElementByHash(solidSet.Element).tag.ProperNameStripLink())
                .Append(isCurrent ? $"{UI.PST_KEYWORD}" : "")
                .Append(heatSign)
                .Append("<pos=39%>|<pos=41%>")
                .Append(GameUtil.GetFormattedMass(solidSet.Mass * solidMultiplier))
                .Append("<pos=65%>|<pos=67%>")
                .Append(
                    GameUtil.GetFormattedCycles(
                        isCurrent ? def.data.BuildUpDuration : solidSet.Duration
                    )
                );
            tooltip
                .Append(
                    isCurrent
                        ? STRINGS
                            .UI.BUILDINGEFFECTS.UWATERVENT.UWATERVENT_CURR //.ToString()
                            .Replace(
                                "{Element}",
                                ElementLoader.FindElementByHash(solidSet.Element).tag.ProperName()
                            )
                            .Replace(
                                "{Temperature}",
                                GameUtil.GetFormattedTemperature(solidSet.Temperature)
                            )
                            .Replace(
                                "{Time Left}",
                                GameUtil.GetFormattedTime(
                                    def.data.BuildUpDuration * (1f - smi.BuildUpProgress)
                                )
                            )
                        : STRINGS
                            .UI.BUILDINGEFFECTS.UWATERVENT.UWATERVENT_CANDS //.ToString()
                            .Replace(
                                "{Element}",
                                ElementLoader
                                    .FindElementByHash(this.solidSet.Element)
                                    .tag.ProperName()
                            )
                )
                .Append("\n")
                .Append(
                    isSeriousHeated ? STRINGS.UI.BUILDINGEFFECTS.UWATERVENT.UWATERVENT_VERYHOTSOLID
                    : isHeated ? STRINGS.UI.BUILDINGEFFECTS.UWATERVENT.UWATERVENT_HOTSOLID
                    : ""
                );
            descriptors.Add(new(text.ToString(), tooltip.ToString()));
        }
    }

    public static void ModifyVanillaStaticStrings()
    {
        Db.Get().MiscStatusItems.UnderwaterVentBuildUpProgress.Name = STRINGS
            .MISC
            .STATUSITEMS
            .UNDERWATERVENTBUILDUPPROGRESS
            .NAME;
        Db.Get().MiscStatusItems.UnderwaterVentBuildUpProgress.tooltipText = STRINGS
            .MISC
            .STATUSITEMS
            .UNDERWATERVENTBUILDUPPROGRESS
            .TOOLTIP;
        Db.Get().MiscStatusItems.UnderwaterVentBlocked.tooltipText = STRINGS
            .MISC
            .STATUSITEMS
            .UNDERWATERVENTBLOCKED
            .TOOLTIP;
    }

    public static void ModifyVanillaDynamicStrings(MiscStatusItems miscStatusItems)
    {
        miscStatusItems.UnderwaterVentBuildUpProgress.resolveStringCallback = (str, data) =>
        {
            UnderwaterVent.Instance instance = (UnderwaterVent.Instance)data;
            str = str.Replace(
                    "{ELEMENT}",
                    ElementLoader.FindElementByHash(instance.def.data.SolidElement).name
                )
                .Replace(
                    "{PERCENTAGE}",
                    GameUtil.GetFormattedPercent(instance.BuildUpProgress * 100f)
                );
            return str;
        };
        miscStatusItems.UnderwaterVentBlocked.resolveStringCallback = (str, data) =>
        {
            UnderwaterVent.Instance instance = (UnderwaterVent.Instance)data;
            str = str.Replace(
                "{ELEMENT}",
                ElementLoader.FindElementByHash(instance.def.data.SolidElement).name
            );
            return str;
        };
    }

    private void ScheduledRetry()
    {
        if (
            (fissureSetIdx != -1 && solidSetIdx != -1)
            || retryHandler.IsValid
            || GameScheduler.Instance == null
        )
            return;

        retryHandler = GameScheduler.Instance.ScheduleNextFrame(nameof(FirstInit), _ =>
        {
            retryHandler = default;
            if (this == null)
                return;
            FirstInit();
            if (fissureSetIdx == -1 || solidSetIdx == -1)
                return;
            Init();
            InitMultiplier();
            GenerateName();
        });
    }

    public static class RandomSets
    {
        public class GasSet
        {
            public SimHashes Element { get; }
            public float Rate { get; }
            public float Temperature { get; }

            public GasSet(SimHashes element, float massRate, float temperature)
            {
                Element = element;
                Rate = massRate;
                Temperature = temperature;
            }

            public GasSet(SimHashes element, float massRate)
                : this(element, massRate, ElementLoader.FindElementByHash(element).lowTemp * 1.1f)
            { }

            public static GasSet? Fallout = DlcManager.IsExpansion1Active()
                ? new(SimHashes.Fallout, 0.025f, 403.15f)
                : null;
            public static GasSet RockGas = new(SimHashes.RockGas, 0.03f, 2830.15f);
            public static GasSet LeadGas = new(SimHashes.LeadGas, 0.05f, 2222.15f);
            public static GasSet Methane = new(SimHashes.Methane, 0.083333336f, 373.15f);
            public static GasSet SourGas = new(SimHashes.SourGas, 0.1f, 373.15f);

            public static GasSet RawGas = ModEntry.isAIOLoaded
                ? new(ElementLoader.FindElementByName("RawNaturalGas").id, 0.1f, 373.15f)
                : Methane;
            public static GasSet MercuryGas = new(SimHashes.MercuryGas, 0.083333336f, 773.15f);

            public static GasSet IronGas = new(SimHashes.IronGas, 0.04f, 3223.15f);
            public static GasSet SulfurGas = new(SimHashes.SulfurGas, 0.05f, 810.15f);
            public static GasSet CarbonDioxide = new(SimHashes.CarbonDioxide, 0.1f, 425.15f);
            public static GasSet ChlorineGas = new(SimHashes.ChlorineGas, 0.06f, 438.15f);
            public static GasSet Hydrogen = new(SimHashes.Hydrogen, 0.083333336f, 363.15f);

            public static GasSet? AmmoniaGas = ModEntry.isAIOLoaded
                ? new(ElementLoader.FindElementByName("AmmoniaGas").id, 0.06f, 423.15f)
                : null;
        }

        public class SolidSet
        {
            public SimHashes Element { get; }
            public float Mass { get; }
            public float Temperature { get; }
            public float Duration { get; }

            public SolidSet(SimHashes element, float mass, float temperature, float duration)
            {
                Element = element;
                Mass = mass;
                Temperature = temperature;
                Duration = duration;
            }

            public static SolidSet UraniumOre = new(SimHashes.UraniumOre, 150f, 363.15f, 1500f);
            public static SolidSet DepletedUranium = new(
                SimHashes.DepletedUranium,
                80f,
                363.15f,
                1800f
            );
            public static SolidSet EnrichedUranium = new(
                SimHashes.EnrichedUranium,
                25f,
                403.15f,
                2400f
            );

            public static SolidSet Granite = new(SimHashes.Granite, 150f, 773.15f, 1200f);
            public static SolidSet IgneousRock = new(SimHashes.IgneousRock, 200f, 873.15f, 900f);
            public static SolidSet MaficRock = new(SimHashes.MaficRock, 250f, 773.15f, 600f);
            public static SolidSet Obsidian = new(SimHashes.Obsidian, 80f, 1273.15f, 2400f);
            public static SolidSet Basalt = new(SimHashes.Basalt, 120f, 973.15f, 1500f);

            public static SolidSet Galena = new(SimHashes.Galena, 200f, 973.15f, 1200f);
            public static SolidSet FoolsGoldHot = new(SimHashes.FoolsGold, 200f, 973.15f, 1500f);
            public static SolidSet SilverZinc = ModEntry.isAIOLoaded
                ? new(ElementLoader.FindElementByName("SolidSilver").id, 150f, 973.15f, 1800f)
                : new(SimHashes.Zinc, 150f, 623.15f, 1800f);
            public static SolidSet Aurichalcite = ModEntry.isAIOLoaded
                ? new(ElementLoader.FindElementByName("AurichalciteOre").id, 200f, 973.15f, 1500f)
                : Galena;
            public static SolidSet Argentite = ModEntry.isAIOLoaded
                ? new(ElementLoader.FindElementByName("ArgentiteOre").id, 150f, 973.15f, 1500f)
                : Galena;

            public static SolidSet SulfurNormal = new(SimHashes.Sulfur, 1000f, 373.15f, 1200f);
            public static SolidSet Peat = new(SimHashes.Peat, 400f, 353.15f, 600f);
            public static SolidSet Coal = new(SimHashes.Carbon, 300f, 373.15f, 600f);
            public static SolidSet Fossil = new(SimHashes.Fossil, 150f, 373.15f, 1200f);
            public static SolidSet Amber = new(SimHashes.Amber, 80f, 331.15f, 1200f);

            public static SolidSet SulfurMore = new(SimHashes.Sulfur, 2000f, 373.15f, 1500f);
            public static SolidSet Salt = new(SimHashes.Salt, 500f, 373.15f, 900f);
            public static SolidSet Lime = new(SimHashes.Lime, 200f, 353.15f, 1500f);
            public static SolidSet FoolsGoldNormal = new(SimHashes.FoolsGold, 150f, 373.15f, 1200f);

            public static SolidSet OilShale = ModEntry.isAIOLoaded
                ? new(ElementLoader.FindElementByName("SolidOilShale").id, 400f, 353.15f, 600f)
                : Coal;
            public static SolidSet Shale = new(SimHashes.Shale, 400f, 373.15f, 600f);
            public static SolidSet Bitumen = new(SimHashes.Bitumen, 300f, 373.15f, 900f);
            public static SolidSet SulfurLess = new(SimHashes.Sulfur, 500f, 373.15f, 1200f);

            public static SolidSet Cinnabar = new(SimHashes.Cinnabar, 1000f, 773.15f, 1800f);
            public static SolidSet Clay = new(SimHashes.Clay, 400f, 623.15f, 600f);

            // 复用SulfurLess
            public static SolidSet SolidBorax = ModEntry.isAIOLoaded
                ? new(ElementLoader.FindElementByName("SolidBorax").id, 300f, 573.15f, 600f)
                : Cinnabar;

            public static SolidSet IronOre = new(SimHashes.IronOre, 400f, 973.15f, 900f);
            public static SolidSet Niobium = new(SimHashes.Niobium, 100f, 2273.15f, 2400f);
            public static SolidSet Rust = new(SimHashes.Rust, 400f, 373.15f, 900f);
            public static SolidSet Wolframite = new(SimHashes.Wolframite, 100f, 2473.15f, 2400f);
            public static SolidSet ChromiteOre = ModEntry.isAIOLoaded
                ? new(
                    ElementLoader.FindElementByName("AIO_ChromiteOre_Solid").id,
                    250f,
                    1773.15f,
                    1500f
                )
                : IronOre;

            // 复用SulfurNormal
            public static SolidSet FoolsGoldWarm = new(SimHashes.FoolsGold, 200f, 723.15f, 1500f);
            public static SolidSet IgneousRockWarm = new(
                SimHashes.IgneousRock,
                200f,
                773.15f,
                900f
            );

            public static SolidSet LimeCarbonate = new(SimHashes.Lime, 250f, 353.15f, 1500f);
            public static SolidSet Conquina = new(SimHashes.Coquina, 400f, 353.15f, 900f);

            // 复用SulfurLess

            public static SolidSet SaltChloride = new(SimHashes.Salt, 600f, 423.15f, 900f);
            public static SolidSet Cuprite = new(SimHashes.Cuprite, 200f, 423.15f, 1500f);
            public static SolidSet BleachStone = new(SimHashes.BleachStone, 150f, 403.15f, 1500f);

            public static SolidSet LimeSerpentine = new(SimHashes.Lime, 250f, 353.15f, 1500f);
            public static SolidSet MaficRockCold = new(SimHashes.MaficRock, 300f, 353.15f, 600f);
            public static SolidSet NickelOre = new(SimHashes.NickelOre, 150f, 353.15f, 1800f);
            public static SolidSet Chloroschist = ModEntry.isAIOLoaded
                ? new(ElementLoader.FindElementByName("Chloroschist").id, 200f, 353.15f, 900f)
                : MaficRockCold;

            public static SolidSet AmmoniumSalt = ModEntry.isAIOLoaded
                ? new(ElementLoader.FindElementByName("AmmoniumSalt").id, 300f, 423.15f, 600f)
                : Salt;
            // 复用Bitumen
            // 复用Shale
        }

        public class FissureSet
        {
            public GasSet gasSet { get; }
            public Dictionary<SolidSet, float> solidSets = new();
            public List<SolidSet> solidSetIdx = new();
            public float solidPrefixSum;
            public static Dictionary<FissureSet, float> fissureSets = new();
            public static List<FissureSet> fissureSetIdx = new();
            public static float weightPrefixSum;
            public string name;

            public FissureSet(
                string name,
                GasSet gasSet,
                float weight,
                params (SolidSet, float)[] solidSets
            )
            {
                if (gasSet == GasSet.Fallout && !DlcManager.IsExpansion1Active())
                    return;
                if (gasSet == GasSet.AmmoniaGas && !ModEntry.isAIOLoaded)
                    return;

                this.name = name;
                this.gasSet = gasSet;
                foreach (var (solidSet, portion) in solidSets)
                {
                    solidPrefixSum += portion;
                    solidSetIdx.Add(solidSet);
                    this.solidSets.Add(solidSet, solidPrefixSum);
                }

                weightPrefixSum += weight;
                fissureSetIdx.Add(this);
                fissureSets.Add(this, weightPrefixSum);
            }

            public static FissureSet RadionuclideFissure = new(
                STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.RAD,
                GasSet.Fallout,
                25f,
                (SolidSet.DepletedUranium, 50f),
                (SolidSet.UraniumOre, 30f),
                (SolidSet.EnrichedUranium, 20f)
            ); // 放射裂隙

            public static FissureSet MagmaticFissure = new(
                STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.MAGMA,
                GasSet.RockGas,
                60f,
                (SolidSet.MaficRock, 50f),
                (SolidSet.IgneousRock, 40f),
                (SolidSet.Granite, 30f),
                (SolidSet.Basalt, 20f),
                (SolidSet.Obsidian, 10f)
            ); // 熔岩裂隙

            public static FissureSet PolymetallicSulfideFissure = ModEntry.isAIOLoaded
                ? new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.METAL_SULFUR,
                    GasSet.LeadGas,
                    60f,
                    (SolidSet.Galena, 50f),
                    (SolidSet.FoolsGoldHot, 40f),
                    (SolidSet.SilverZinc, 30f),
                    (SolidSet.Aurichalcite, 30f),
                    (SolidSet.Argentite, 30f)
                )
                : new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.METAL_SULFUR,
                    GasSet.LeadGas,
                    60f,
                    (SolidSet.Galena, 50f),
                    (SolidSet.FoolsGoldHot, 40f),
                    (SolidSet.SilverZinc, 30f)
                ); // 金属硫化物裂隙

            public static FissureSet MethaneFissure = new(
                STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.METHANE,
                GasSet.Methane,
                200f,
                (SolidSet.SulfurNormal, 50f),
                (SolidSet.Peat, 50f),
                (SolidSet.Coal, 40f),
                (SolidSet.Fossil, 20f),
                (SolidSet.Amber, 10f)
            ); // 天然气裂隙

            public static FissureSet SourGasFissure = new(
                STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.SOUR,
                GasSet.SourGas,
                120f,
                (SolidSet.SulfurMore, 50f),
                (SolidSet.Salt, 30f),
                (SolidSet.Lime, 20f),
                (SolidSet.FoolsGoldNormal, 20f)
            ); // 酸气裂隙

            public static FissureSet CrudeGasFissure = ModEntry.isAIOLoaded
                ? new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.CRUDE,
                    GasSet.RawGas,
                    100f,
                    (SolidSet.OilShale, 50f),
                    (SolidSet.Shale, 40f),
                    (SolidSet.Bitumen, 30f),
                    (SolidSet.SulfurLess, 20f)
                )
                : MethaneFissure; // 原料气裂隙

            public static FissureSet MercurialFissure = ModEntry.isAIOLoaded
                ? new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.MERCURY,
                    GasSet.MercuryGas,
                    50f,
                    (SolidSet.Cinnabar, 50f),
                    (SolidSet.Clay, 30f),
                    (SolidSet.SulfurLess, 20f),
                    (SolidSet.SolidBorax, 20f)
                )
                : new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.MERCURY,
                    GasSet.MercuryGas,
                    50f,
                    (SolidSet.Cinnabar, 50f),
                    (SolidSet.Clay, 30f),
                    (SolidSet.SulfurLess, 20f)
                ); // 热汞裂隙

            public static FissureSet ColumbiteFissure = ModEntry.isAIOLoaded
                ? new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.NB_FE,
                    GasSet.IronGas,
                    15f,
                    (SolidSet.IronOre, 50f),
                    (SolidSet.Niobium, 30f),
                    (SolidSet.Rust, 30f),
                    (SolidSet.Wolframite, 10f),
                    (SolidSet.ChromiteOre, 20f)
                )
                : new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.NB_FE,
                    GasSet.IronGas,
                    15f,
                    (SolidSet.IronOre, 50f),
                    (SolidSet.Niobium, 30f),
                    (SolidSet.Rust, 30f),
                    (SolidSet.Wolframite, 10f)
                ); // 铌铁裂隙

            public static FissureSet VolcanoSolfataraFissure = new(
                STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.VOLCANO,
                GasSet.SulfurGas,
                80f,
                (SolidSet.SulfurNormal, 50f),
                (SolidSet.FoolsGoldWarm, 30f),
                (SolidSet.IgneousRockWarm, 20f)
            ); // 火山硫质裂隙

            public static FissureSet CarbonicFissure = new(
                STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.CARBON,
                GasSet.CarbonDioxide,
                120f,
                (SolidSet.LimeCarbonate, 50f),
                (SolidSet.Conquina, 30f),
                (SolidSet.SulfurLess, 20f)
            ); // 碳酸裂隙

            public static FissureSet ChlorideFissure = new(
                STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.CHLORIDE,
                GasSet.ChlorineGas,
                70f,
                (SolidSet.SaltChloride, 50f),
                (SolidSet.Cuprite, 30f),
                (SolidSet.BleachStone, 20f)
            ); // 氯化物裂隙

            public static FissureSet NickelHydrogenFissure = ModEntry.isAIOLoaded
                ? new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.NI_H,
                    GasSet.Hydrogen,
                    100f,
                    (SolidSet.LimeSerpentine, 50f),
                    (SolidSet.MaficRockCold, 40f),
                    (SolidSet.NickelOre, 20f),
                    (SolidSet.Chloroschist, 20f)
                )
                : new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.NI_H,
                    GasSet.Hydrogen,
                    100f,
                    (SolidSet.LimeSerpentine, 50f),
                    (SolidSet.MaficRockCold, 40f),
                    (SolidSet.NickelOre, 20f)
                ); // 镍氢裂隙

            public static FissureSet AmmoniacalFissure = ModEntry.isAIOLoaded
                ? new(
                    STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.TYPE.AMMONIA,
                    GasSet.AmmoniaGas,
                    50f,
                    (SolidSet.AmmoniumSalt, 50f),
                    (SolidSet.Bitumen, 30f),
                    (SolidSet.Shale, 30f)
                )
                : MethaneFissure; // 富氨裂隙
        }

        public static void ModifyData(
            ref UnderwaterVent.Data data,
            GasSet gasSet,
            [CallerArgumentExpression("gasSet")] string setName = "!DEFAULT SET!"
        )
        {
            if (
                IsSetNotExist(gasSet, setName)
                || IsStateInvalid(gasSet)
                || IsTemperatureInvalid(gasSet)
            )
                return;
            data.BubbleElement = gasSet.Element;
            data.BubbleMassRate = gasSet.Rate;
            data.BubbleTemp = gasSet.Temperature;
        }

        public static void ModifyData(
            ref UnderwaterVent.Data data,
            SolidSet solidSet,
            [CallerArgumentExpression("solidSet")] string setName = "!DEFAULT SET!"
        )
        {
            if (
                IsSetNotExist(solidSet, setName)
                || IsStateInvalid(solidSet)
                || IsTemperatureInvalid(solidSet)
            )
                return;
            data.SolidElement = solidSet.Element;
            data.SolidMass = solidSet.Mass;
            data.SolidTemp = solidSet.Temperature;
            data.BuildUpDuration = solidSet.Duration;
        }

        public static void ModifyData(
            ref UnderwaterVent.Data data,
            GasSet gasSet,
            SolidSet solidSet
        )
        {
            ModifyData(ref data, gasSet);
            ModifyData(ref data, solidSet);
        }

        public static void ModifyData(
            ref UnderwaterVent.Data data,
            FissureSet fissureSet,
            int solidSetIdx
        )
        {
            ModifyData(ref data, fissureSet.gasSet, fissureSet.solidSetIdx[solidSetIdx]);
        }

        private static bool IsStateInvalid(GasSet gasSet)
        {
            Element element = ElementLoader.FindElementByHash(gasSet.Element);

            if (element.IsGas)
                return false;
            LogUtil.Error(
                $"Required state is Gas but provided state is {element.state.ToString()}!\n",
                "Stopping modify Thermal Gas Fissure data!\n"
            );
            return true;
        }

        private static bool IsStateInvalid(SolidSet solidSet)
        {
            Element element = ElementLoader.FindElementByHash(solidSet.Element);

            if (element.IsSolid)
                return false;
            LogUtil.Error(
                $"Required state is Solid but provided state is {element.state.ToString()}!\n",
                "Stopping modify Thermal Gas Fissure data!\n"
            );
            return true;
        }

        private static bool IsTemperatureInvalid(GasSet gasSet)
        {
            Element element = ElementLoader.FindElementByHash(gasSet.Element);
            float lowTemp = element.lowTemp;

            if (lowTemp < gasSet.Temperature)
                return false;
            LogUtil.Error(
                $"The provided temperature {gasSet.Temperature} K is lower than the lowest temperature of the element {element} {lowTemp} K!\n",
                "Stopping modify Thermal Gas Fissure data!\n"
            );
            return true;
        }

        private static bool IsTemperatureInvalid(SolidSet solidSet)
        {
            Element element = ElementLoader.FindElementByHash(solidSet.Element);
            float highTemp = element.highTemp;

            if (solidSet.Temperature < highTemp)
                return false;
            LogUtil.Error(
                $"The provided temperature {solidSet.Temperature} K is higher than the highest temperature of the element {element} {highTemp} K!\n",
                "Stopping modify Thermal Gas Fissure data!\n"
            );
            return true;
        }

        private static bool IsSetNotExist(object? set, string name)
        {
            if (set != null)
                return false;
            LogUtil.Error(
                $"Target Set {name} does not exist! May be caused by disabling relevant mods.\n",
                "Stopping modify Thermal Gas Fissure data!\n"
            );
            return true;
        }
    }
}

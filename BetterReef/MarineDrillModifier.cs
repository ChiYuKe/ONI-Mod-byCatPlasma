#region

using System;
using System.Collections.Generic;
using CatUtilLib;
using KSerialization;
using STRINGS;
using UnityEngine;

#endregion

namespace BetterReef;

[SerializationConfig(MemberSerialization.OptIn)]
public class MarineDrillModifier
    : KMonoBehaviour,
        IGameObjectEffectDescriptor,
        ISim1000ms,
        FewOptionSideScreen.IFewOptionSideScreen
{
    [Serialize]
    private readonly UnderwaterVentDrill.Def def = new()
    {
        WorkDuration = -1f,
        DiamondConsumptionRate = -1f,
    };

    private UnderwaterVentDrill.Instance smi;
    public static List<FewOptionSideScreen.IFewOptionSideScreen.Option> options { get; } = new();

    protected override void OnSpawn()
    {
        base.OnSpawn();
        smi = gameObject.GetSMI<UnderwaterVentDrill.Instance>();
        if (def.DiamondTag == null)
            def.DiamondTag = smi.def.DiamondTag;
        if (def.ProgressBarOffset == default)
            def.ProgressBarOffset = smi.def.ProgressBarOffset;
        smi.def = def;
        ApplyModifiers();
        InitOptions();
    }

    private (float workDuration, float diamondConsumptionRate) GenData(
        GameObject vent,
        UnderwaterVentRandomizer.RandomSets.SolidSet? solidSet = null
    )
    {
        UnderwaterVentRandomizer randomizer = vent.GetComponent<UnderwaterVentRandomizer>();
        if (solidSet == null)
            solidSet = randomizer.GetSolidSet();
        Element target = ElementLoader.FindElementByHash(randomizer.GetSolidElement()),
            std = ElementLoader.FindElementByHash(SimHashes.Sulfur),
            drill = ElementLoader.FindElementByTag(def.DiamondTag);
        List<int> cells = randomizer.GetCells();

        List<float> mass = new(),
            thermalConductivity = new(),
            minVerticalFlow = new();
        Dictionary<float, float> molarMass = new(),
            temperature = new();
        foreach (int cell in cells)
        {
            float tempMass = Grid.Mass[cell],
                tempTemperature = Grid.Temperature[cell];
            Element element = Grid.Element[cell];

            mass.Add(tempMass);
            thermalConductivity.Add(element.thermalConductivity);
            minVerticalFlow.Add(element.minVerticalFlow);
            if (!molarMass.TryAdd(element.molarMass, tempMass))
                molarMass[element.molarMass] += tempMass;
            if (!temperature.TryAdd(tempTemperature, tempMass))
                temperature[tempTemperature] += tempMass;
        }

        float rawTime =
            744.24f
            * Mathf.Sqrt((target.hardness + 1f) / (drill.hardness + 1f))
            * Mathf.Pow(solidSet.Mass / 1000f, 0.7f)
            * Mathf.Pow(
                target.thermalConductivity / Mathf.Max(drill.thermalConductivity, 2f),
                0.15f
            )
            * Mathf.Pow(drill.specificHeatCapacity / target.specificHeatCapacity, 0.12f)
            * Mathf.Pow(drill.molarMass, 0.08f)
            * Mathf.Pow(
                randomizer.GetHydraulicPressure(
                    MathUtils.ArithmeticAverage(mass),
                    MathUtils.WeightedAverage(molarMass),
                    MathUtils.HarmonicAverage(thermalConductivity),
                    MathUtils.ArithmeticAverage(minVerticalFlow),
                    cells.Count
                ),
                -0.25f
            )
            * (1f + 0.22f * MathF.Tanh((solidSet.Temperature - 420f) / 185f));
        // t = (rawTime - 60f) / 90f,
        // s = (rawTime - 450f) / 150f,
        // realTime = rawTime switch
        // {
        //     < 60f => 60f,
        //     >= 60f and < 150f => 60f + 90f * (3 * MathUtils.Square(t) - 2 * MathUtils.Cube(t)),
        //     >= 150f and < 450f => rawTime,
        //     >= 450f and < 600f => 450f + 150f * (3 * MathUtils.Square(s) - 2 * MathUtils.Cube(s)),
        //     >= 600f => 600f
        // };

        float rawRate =
            7529.26f
            * Mathf.Pow(Mathf.Sqrt((target.hardness + 1f) / (std.hardness + 1f)), 0.5f)
            * Mathf.Pow(solidSet.Mass / 1000f, 0.82f)
            * Mathf.Pow((target.hardness + 1f) / (drill.hardness + 1f), 0.3f)
            * Mathf.Pow(
                (target.thermalConductivity * target.specificHeatCapacity)
                    / (Mathf.Max(drill.thermalConductivity, 2f) * drill.specificHeatCapacity),
                0.15f
            )
            * Mathf.Pow(
                randomizer.GetHydraulicPressure(
                    MathUtils.ArithmeticAverage(mass),
                    MathUtils.WeightedAverage(molarMass),
                    MathUtils.HarmonicAverage(thermalConductivity),
                    MathUtils.ArithmeticAverage(minVerticalFlow),
                    cells.Count
                ),
                -0.17f
            )
            * (0.46f + 0.54f * MathF.Tanh((solidSet.Temperature - 395f) / 145f));
        // u = (Mathf.Log10(rawRate) - 2f) / 0.5f,
        // v = (Mathf.Log10(rawRate) - 3.5f) / 0.5f,
        // realRate = Mathf.Pow(10f, Mathf.Log10(rawRate) switch
        // {
        //     < 2f => 2f,
        //     >= 2f and < 2.5f => 2f + 0.5f * (3 * MathUtils.Square(u) - 2 * MathUtils.Cube(u)),
        //     >= 2.5f and < 3.5f => Mathf.Log10(rawRate),
        //     >= 3.5f and < 4f => 3.5f + 0.5f * (3 * MathUtils.Square(v) - 2 * MathUtils.Cube(v)),
        //     >= 4f => 4f
        // } - 3f);

        return (rawTime, rawRate / 1000f);
    }

    private void ApplyModifiers()
    {
        if (def.WorkDuration < 0 || def.DiamondConsumptionRate < 0)
            UpdateModifier();
        UpdateCapacity();
    }

    public void UpdateModifier()
    {
        (def.WorkDuration, def.DiamondConsumptionRate) = GenData(
            Grid.Objects[
                Grid.PosToCell(gameObject.transform.GetPosition()),
                (int)ObjectLayer.Building
            ]
        );
    }

    private void UpdateCapacity()
    {
        UnderwaterVentRandomizer.RandomSets.FissureSet fissureSet = Grid.Objects[
                Grid.PosToCell(gameObject.transform.GetPosition()),
                (int)ObjectLayer.Building
            ]
            .GetComponent<UnderwaterVentRandomizer>()
            .GetFissureSet();
        List<float> materialConsumptions = new();
        foreach (UnderwaterVentRandomizer.RandomSets.SolidSet solidSet in fissureSet.solidSetIdx)
        {
            (float workDuration, float diamondConsumptionRate) = GenData(
                Grid.Objects[
                    Grid.PosToCell(gameObject.transform.GetPosition()),
                    (int)ObjectLayer.Building
                ],
                solidSet
            );
            materialConsumptions.Add(workDuration * diamondConsumptionRate);
        }
        smi.GetComponent<Storage>().capacityKg = 2f * Mathf.Max(materialConsumptions.ToArray());
        smi.GetComponent<ManualDeliveryKG>().capacity =
            2f * Mathf.Max(materialConsumptions.ToArray());
        smi.GetComponent<ManualDeliveryKG>().refillMass =
            0.8f * Mathf.Max(materialConsumptions.ToArray());
    }

    public void CollectDescriptors(GameObject go, List<Descriptor> descriptors)
    {
        descriptors.Add(
            new(
                string.Format(
                    STRINGS.UI.BUILDINGEFFECTS.UWATER_DRILL.UNDERWATERVENT_DRILL_DURATION,
                    def.WorkDuration > 1200f
                        ? GameUtil.GetFormattedCycles(def.WorkDuration)
                        : GameUtil.GetFormattedTime(def.WorkDuration)
                ),
                STRINGS.UI.BUILDINGEFFECTS.UWATER_DRILL.TOOLTIP.UNDERWATERVENT_DRILL_DURATION_TOOLTIP.Replace(
                    "{TIME}",
                    def.WorkDuration > 1200f
                        ? GameUtil.GetFormattedCycles(def.WorkDuration)
                        : GameUtil.GetFormattedTime(def.WorkDuration)
                )
                    + (
                        def.WorkDuration > 150f
                            ? "\n\n<color=orange>⚠</color> "
                                + STRINGS
                                    .UI
                                    .BUILDINGEFFECTS
                                    .UWATER_DRILL
                                    .TOOLTIP
                                    .UNDERWATERVENT_DRILL_DURATION_LONG
                            : ""
                    )
            )
        );
        descriptors.Add(
            new(
                STRINGS
                    .UI.BUILDINGEFFECTS.UWATER_DRILL.UNDERWATERVENT_DIAMOND_CONSUMPTION.Replace(
                        "{ELEMENT}",
                        def.DiamondTag.ProperName()
                    )
                    .Replace(
                        "{RATE}",
                        GameUtil.GetFormattedMass(
                            def.DiamondConsumptionRate < 0f ? 1f : def.DiamondConsumptionRate,
                            GameUtil.TimeSlice.PerSecond
                        )
                    ),
                STRINGS
                    .UI.BUILDINGEFFECTS.UWATER_DRILL.TOOLTIP.UNDERWATERVENT_DIAMOND_CONSUMPTION_TOOLTIP.Replace(
                        "{ELEMENT}",
                        def.DiamondTag.ProperName()
                    )
                    .Replace(
                        "{RATE}",
                        GameUtil.GetFormattedMass(
                            def.DiamondConsumptionRate,
                            GameUtil.TimeSlice.PerSecond
                        )
                    )
                    + (
                        def.DiamondConsumptionRate > 0.7f
                            ? "\n\n<color=orange>⚠</color> "
                                + STRINGS
                                    .UI
                                    .BUILDINGEFFECTS
                                    .UWATER_DRILL
                                    .TOOLTIP
                                    .UNDERWATERVENT_DIAMOND_CONSUMPTION_LARGE
                            : ""
                    ),
                Descriptor.DescriptorType.Requirement
            )
        );
    }

    public void Sim1000ms(float dt)
    {
        if (!smi.IsInsideState(smi.sm.operational.working.loop))
            return;
        UpdateModifier();
    }

    private static void InitOptions()
    {
        if (options.Count != 0)
            return;
        options.Add(
            new(
                SimHashes.Diamond.CreateTag(),
                ELEMENTS.DIAMOND.NAME,
                Def.GetUISprite(SimHashes.Diamond.CreateTag()),
                SimHashes.Diamond.CreateTag().ProperName()
                    + "\n"
                    + ELEMENTS.DIAMOND.DESC
                    + "\n\n"
                    + STRINGS
                        .BUILDINGS.PREFABS.UWATER_DRILL.OPTION_TOOLTIPS.UNI.Replace(
                            "{DRILL}",
                            GameUtil.GetFormattedPercent(100f)
                        )
                        .Replace("{CONSUME}", GameUtil.GetFormattedPercent(100f))
            )
        );
        AppendOptions(SimHashes.Cobalt);
        AppendOptions(SimHashes.Steel);
        AppendOptions(SimHashes.Tungsten);
        if (DlcManager.IsExpansion1Active())
            AppendOptions(SimHashes.DepletedUranium);
        AppendOptions(SimHashes.TempConductorSolid);
        AppendOptions(SimHashes.Granite);
        AppendOptions(SimHashes.Katairite);
        AppendOptions(SimHashes.Obsidian);
        AppendOptions(ElementLoader.FindElementByName("Plasteel")?.id);
        AppendOptions(ElementLoader.FindElementByName("CarbonFiber")?.id);
        AppendOptions(ElementLoader.FindElementByName("UnobtaniumAlloy")?.id);
    }

    private static void AppendOptions(SimHashes? elementHash)
    {
        if (elementHash == null)
            return;
        SimHashes hash = elementHash.Value;
        Tag elementTag = hash.CreateTag();
        var (timeEfficiency, rateEfficiency) = GetEfficiencies(elementTag);
        options.Add(
            new(
                elementTag,
                elementTag.ProperNameStripLink(),
                Def.GetUISprite(elementTag),
                elementTag.ProperName()
                    + "\n"
                    + ElementLoader.GetElement(elementTag).description
                    + "\n\n"
                    + STRINGS
                        .BUILDINGS.PREFABS.UWATER_DRILL.OPTION_TOOLTIPS.UNI.Replace(
                            "{DRILL}",
                            GameUtil.GetFormattedPercent(100f * timeEfficiency)
                        )
                        .Replace("{CONSUME}", GameUtil.GetFormattedPercent(100f * rateEfficiency))
            )
        );
    }

    private static (float timeEfficiency, float rateEfficiency) GetEfficiencies(Tag tag)
    {
        Element drill = ElementLoader.GetElement(tag),
            diamond = ElementLoader.FindElementByHash(SimHashes.Diamond);
        float timeEfficiency =
                Mathf.Sqrt((drill.hardness + 1f) / (diamond.hardness + 1f))
                * Mathf.Pow(
                    Mathf.Max(drill.thermalConductivity, 2f) / diamond.thermalConductivity,
                    0.15f
                )
                * Mathf.Pow(diamond.specificHeatCapacity / drill.specificHeatCapacity, 0.12f)
                * Mathf.Pow(diamond.molarMass / drill.molarMass, 0.08f),
            rateEfficiency =
                Mathf.Pow((drill.hardness + 1f) / (diamond.hardness + 1f), 0.3f)
                * Mathf.Pow(
                    (Mathf.Max(drill.thermalConductivity, 2f) * drill.specificHeatCapacity)
                        / (diamond.thermalConductivity * diamond.specificHeatCapacity),
                    0.15f
                );
        return (timeEfficiency, rateEfficiency);
    }

    public FewOptionSideScreen.IFewOptionSideScreen.Option[] GetOptions()
    {
        return [.. options];
    }

    public Tag GetSelectedOption()
    {
        return def.DiamondTag;
    }

    public void OnOptionSelected(FewOptionSideScreen.IFewOptionSideScreen.Option option)
    {
        if (def.DiamondTag == option.tag)
            return;
        def.DiamondTag = option.tag;
        gameObject.GetComponent<ManualDeliveryKG>().RequestedItemTag = option.tag;
        gameObject.GetComponent<Storage>().DropAll();
        UpdateModifier();
        UpdateCapacity();
    }
}

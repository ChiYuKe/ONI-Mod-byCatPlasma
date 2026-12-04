#region

extern alias PLib;
using System;
using System.Collections.Generic;
using CatUtilLib;
using HarmonyLib;
using KSerialization;
using PLib::PeterHan.PLib.UI;
using UnityEngine;
using UnityEngine.UI;

#endregion

namespace BetterReef;

[SerializationConfig(MemberSerialization.OptIn)]
public class ReefGeneratorModifier : KMonoBehaviour, ISim200ms
{
    // [Serialize] private float normalMultiplier;
    // [Serialize] private float tuneupMultiplier;
    // [Serialize] private bool isTuneup;
    // public float multiplier = -1f;
    //
    // private AttributeModifier modifier;
    //
    // private bool isApplied;
    // private SchedulerHandle retryHandler;
    //
    // private ReefGenerator.Instance smi;
    //
    // protected override void OnSpawn()
    // {
    //     base.OnSpawn();
    //     smi = gameObject.GetSMI<ReefGenerator.Instance>();
    //     ApplyMultiplier();
    // }
    //
    // protected override void OnPrefabInit()
    // {
    //     base.OnPrefabInit();
    //     modifier = new AttributeModifier(Db.Get().Attributes.GeneratorOutput.Id, 0, is_readonly: false);
    //     gameObject.GetAttributes().Add(modifier);
    // }
    //
    // protected override void OnCleanUp()
    // {
    //     retryHandler.ClearScheduler();
    //     base.OnCleanUp();
    // }
    //
    // private void ApplyMultiplier()
    // {
    //     if (isApplied) return;
    //
    //     retryHandler.ClearScheduler();
    //
    //     int cell = Grid.PosToCell(smi.transform.GetPosition());
    //     if (!Grid.IsValidCell(cell))
    //     {
    //         ScheduledRetry();
    //         return;
    //     }
    //
    //     GameObject geyser = Grid.Objects[cell, (int)ObjectLayer.Building];
    //     Generator generator = smi.GetComponent<Generator>();
    //     if  (geyser == null || generator == null)
    //     {
    //         ScheduledRetry();
    //         return;
    //     }
    //
    //     // normalMultiplier = Mathf.Sqrt(geyser.GetComponent<ReefGeyserRandomizer>().GetExhaleMultiplier());
    //     tuneupMultiplier = normalMultiplier * 1.5f - 0.5f;
    //
    //     multiplier = isTuneup ? tuneupMultiplier : normalMultiplier;
    //     UpdateModifier();
    //
    //     isApplied = true;
    // }
    //
    // private void UpdateModifier() => modifier.SetValue((multiplier - 1)*100);
    //
    // private void ScheduledRetry()
    // {
    //     if (isApplied || retryHandler.IsValid || GameScheduler.Instance == null) return;
    //     retryHandler = GameScheduler.Instance.ScheduleNextFrame(
    //         nameof(ApplyMultiplier),
    //         _ =>
    //         {
    //             retryHandler = default;
    //             if (this != null) ApplyMultiplier();
    //         }
    //     );
    // }
    //
    // public void TuneupStart()
    // {
    //     isTuneup = true;
    //     if (Mathf.Approximately(multiplier, tuneupMultiplier)) return;
    //     multiplier = tuneupMultiplier;
    //     UpdateModifier();
    // }
    //
    // public void TuneupEnd()
    // {
    //     isTuneup = false;
    //     if (Mathf.Approximately(multiplier, normalMultiplier)) return;
    //     multiplier = normalMultiplier;
    //     UpdateModifier();
    // }

    [MyCmpGet]
    KBatchedAnimController controller;

    private static readonly (string main, string fg) HubSymbols = ("wheel_mid", "fg_wheel_mid");
    private static readonly (string main, string fg) HubSymbols1 = ("crank_axle", "fg_crank_axle");
    private static readonly (string main, string fg) BladeSymbols = ("paddle_01", "fg_paddle_01");
    private static readonly (string main, string fg) CasingSymbols = (
        "crank_generator",
        "fg_crank_generator"
    );

    private KAnimControllerBase.KAnimEvent _changeColor;

    protected override void OnSpawn()
    {
        base.OnSpawn();

        _changeColor = _ =>
        {
            GameScheduler.Instance.ScheduleNextGameTick("TintNextTick", __ =>
                ApplySlots("Steel", "Iron", "Nickel")
            );
        };
        controller.onAnimEnter += _changeColor;
    }

    protected override void OnCleanUp()
    {
        controller.onAnimEnter -= _changeColor;

        base.OnCleanUp();
    }

    public void Sim200ms(float dt) { }

    public void ApplySlots(string hubElement, string bladeElement, string casingElement)
    {
        TintSlot(hubElement, HubSymbols, HubSymbols1);
        TintSlot(bladeElement, BladeSymbols);
        TintSlot(casingElement, CasingSymbols);
    }

    private void TintSlot(string elementName, params ReadOnlySpan<(string main, string fg)> symbols)
    {
        var element = ElementLoader.FindElementByName(elementName);
        if (element?.substance == null)
            return;

        Color.RGBToHSV(element.substance.colour, out float h, out float s, out float v);
        s = Mathf.Clamp01(s * 2.5f);
        v = Mathf.Lerp(0.4f, 0.95f, element.hardness / 255f);

        Color c = Color.HSVToRGB(h, s, v);
        c.a = 1f;
        c = Color.Lerp(c, Color.white, 0.15f);

        foreach (var symbol in symbols)
        {
            controller.SetSymbolTint(symbol.main, c);
            controller.SetSymbolTint(symbol.fg, c);
        }
    }
}

internal class BladeMaterialSelectSideScreen : SideScreenContent
{
    private static readonly List<LocString> TabNames =
    [
        STRINGS.UI.BUILDINGSELECTORS.REEF_GENERATOR.HUB,
        STRINGS.UI.BUILDINGSELECTORS.REEF_GENERATOR.BLADE,
        STRINGS.UI.BUILDINGSELECTORS.REEF_GENERATOR.CASING,
    ];
    private static readonly Dictionary<Section, (Tag tag, float mass)> MaterialMass = new(3)
    {
        {
            Section.Hub,
            (TagManager.Create(string.Join('&', GameTags.Metal, GameTags.RefinedMetal)), 50f)
        },
        {
            Section.Blade,
            (TagManager.Create(string.Join('&', GameTags.Ore, GameTags.Metal)), 100f)
        },
        {
            Section.Casing,
            (
                TagManager.Create(
                    string.Join(
                        '&',
                        GameTags.Ore,
                        GameTags.Metal,
                        GameTags.RefinedMetal,
                        GameTags.Plastic
                    )
                ),
                50f
            )
        },
    };
    internal static MaterialSelectionPanel? CachedSelectionPanel;

    private enum Section
    {
        Hub,
        Blade,
        Casing,
    }

    private ReefGeneratorModifier? modifier;

    private readonly Dictionary<Section, GameObject> tabLabels = new(3);
    private readonly Dictionary<Section, MultiToggle> headerToggles = new(3);
    private readonly Dictionary<Section, GameObject> tabBodies = new(3);

    private readonly Dictionary<Section, MaterialSelector> selectors = new(3);
    private readonly Dictionary<Section, Tag> pendingTags = new(3);

    private bool uiBuilt;

    public override bool IsValidForTarget(GameObject target) =>
        target.GetComponent<ReefGeneratorModifier>() != null;

    public override string GetTitle() => STRINGS.UI.BUILDINGSELECTORS.REEF_GENERATOR.TITLE;

    protected override void OnPrefabInit()
    {
        base.OnPrefabInit();
        if (uiBuilt)
            return;
        BuildFoldUI();
        BuildSelectors();
        uiBuilt = true;
        CatUIUtils.Clear1Px(gameObject);
    }

    public override void SetTarget(GameObject target)
    {
        base.SetTarget(target);
        modifier = target.GetComponent<ReefGeneratorModifier>();

        pendingTags[Section.Hub] = SimHashes.Steel.CreateTag();
        pendingTags[Section.Blade] = SimHashes.Steel.CreateTag();
        pendingTags[Section.Casing] = SimHashes.Steel.CreateTag();

        foreach (Section section in Enum.GetValues(typeof(Section)))
        {
            RefreshHeader(section);
            if (tabBodies.TryGetValue(section, out GameObject tabBody) && tabBody.activeSelf)
                ConfigureSection(section);
        }
    }

    public override void ClearTarget()
    {
        modifier = null;
        base.ClearTarget();
    }

    protected override void OnShow(bool show)
    {
        base.OnShow(show);
        if (!show || modifier == null)
            return;
        foreach (Section section in Enum.GetValues(typeof(Section)))
            if (tabBodies.TryGetValue(section, out GameObject tabBody) && tabBody.activeSelf)
                ConfigureSection(section);
    }

    private void BuildFoldUI()
    {
        PPanel selectorRoot = new("RotorRootPanel")
        {
            Direction = PanelDirection.Vertical,
            Alignment = TextAnchor.UpperLeft,
            Spacing = 4,
            Margin = new(6, 6, 6, 6),
            FlexSize = Vector2.right,
        };

        foreach (Section section in Enum.GetValues(typeof(Section)))
        {
            selectorRoot.AddChild(
                new PPanel($"HeaderHost{section.ToString()}")
                {
                    Direction = PanelDirection.Horizontal,
                    FlexSize = Vector2.right,
                }.AddOnRealize(host =>
                {
                    GameObject? vanillaPrefab = CatUIUtils.GetHeaderPrefab();
                    if (vanillaPrefab == null)
                        return;

                    GameObject header = Util.KInstantiateUI(vanillaPrefab, host, true);
                    if (header.TryGetComponent(out PlanSubCategoryToggle old))
                        Destroy(old);

                    LayoutElement layoutElement = header.AddOrGet<LayoutElement>();
                    layoutElement.minHeight = layoutElement.preferredHeight = 24f;
                    layoutElement.flexibleWidth = 1f;

                    MultiToggle toggle = header.GetComponent<MultiToggle>();
                    toggle.onClick += () =>
                    {
                        if (!tabBodies.TryGetValue(section, out GameObject tabBody))
                            return;

                        bool open = !tabBody.activeSelf;
                        tabBody.SetActive(open); // 激活Selector不然不会初始化
                        headerToggles.GetValueSafe(section).ChangeState(open ? 0 : 1);
                        if (open)
                            ConfigureSection(section);
                        PUIUtils.ForceLayoutRebuild(gameObject);
                    };
                    toggle.ChangeState(1, true);

                    headerToggles[section] = toggle;
                    tabLabels[section] = header;
                    RefreshHeader(section);
                })
            );

            selectorRoot.AddChild(
                new PPanel($"Body{section.ToString()}")
                {
                    Direction = PanelDirection.Vertical,
                    FlexSize = Vector2.right,
                }.AddOnRealize(go =>
                {
                    tabBodies[section] = go;
                    Image img = go.AddOrGet<Image>();
                    img.color = Color.clear;
                    img.raycastTarget = true;
                })
            );
        }

        new PPanel("RootPanel") { FlexSize = Vector2.right }
            .AddChild(
                new PPanel("SelectorTitleHost")
                {
                    Direction = PanelDirection.Vertical,
                    FlexSize = Vector2.right,
                }.AddOnRealize(host =>
                {
                    GameObject? vanillaPrefab = CatUIUtils.GetTabTitleBar();
                    if (vanillaPrefab == null)
                        return;

                    GameObject bar = Util.KInstantiateUI(vanillaPrefab, host, true);
                    bar.GetComponentInChildren<LocText>(true)?.SetText(GetTitle());

                    LayoutElement layoutElement = bar.AddOrGet<LayoutElement>();
                    layoutElement.ignoreLayout = false;
                    layoutElement.minHeight = layoutElement.preferredHeight = 24f;
                    layoutElement.flexibleWidth = 1f;
                })
            )
            .AddChild(
                new PScrollPane("RotorScrollPane")
                {
                    Child = selectorRoot,
                    ScrollVertical = true,
                    ScrollHorizontal = false,
                    AlwaysShowVertical = false,
                    FlexSize = Vector2.right,
                    TrackSize = 6f,
                }.AddOnRealize(go =>
                {
                    LayoutElement layoutElement = go.AddOrGet<LayoutElement>();
                    layoutElement.layoutPriority = 10;
                    layoutElement.minHeight = layoutElement.preferredHeight = 400f;
                    layoutElement.flexibleWidth = 1f;
                })
            )
            .AddTo(gameObject);

        foreach (GameObject tabBody in tabBodies.Values)
            tabBody.SetActive(false);
    }

    private void BuildSelectors()
    {
        GameObject? template = CatUIUtils.GetMaterialSelectorTemplate();
        if (template == null)
        {
            LogUtil.Debug(
                $"[{nameof(BladeMaterialSelectSideScreen)}] MaterialSelectorTemplate not found in Material tab"
            );
            return;
        }

        foreach (Section section in Enum.GetValues(typeof(Section)))
        {
            if (!tabBodies.TryGetValue(section, out GameObject tabBody))
                continue;

            MaterialSelector selector = Util.KInstantiateUI<MaterialSelector>(
                template,
                tabBody,
                true
            );
            selector.selectorIndex = (int)section;
            selector.Headerbar.SetActive(false);
            if (selector.ScrollRect != null)
                CatUIUtils.FixPScrollDrag(selector.ScrollRect.gameObject);
            selector.selectMaterialActions += () =>
            {
                pendingTags[section] = selector.CurrentSelectedElement;
                RefreshHeader(section);
            };
            selectors[section] = selector;
        }
    }

    private void ConfigureSection(Section section)
    {
        if (!selectors.TryGetValue(section, out MaterialSelector selector))
            return;

        (Tag materialTag, float mass) = MaterialMass.GetValueSafe(section);
        selector.ConfigureScreen(new Recipe.Ingredient(materialTag, mass), null);
        selector.ToggleShowDescriptorsPanel(true);

        if (
            pendingTags.TryGetValue(section, out Tag curTag)
            && curTag != Tag.Invalid
            && selector.ElementToggles.ContainsKey(curTag)
        )
            selector.TrySelectMaterial(curTag, null);
    }

    private void RefreshHeader(Section section)
    {
        if (!tabLabels.TryGetValue(section, out GameObject tabLabel))
            return;
        pendingTags.TryGetValue(section, out Tag cur);
        if (cur == Tag.Invalid || cur == null)
            return;
        tabLabel
            .GetComponentInChildren<LocText>(true)
            .SetText($"{TabNames[(int)section]} · {cur.ProperName()}");
    }
}

internal class BladeDataPreviewSideScreen : SideScreenContent
{
    private ReefGeneratorModifier? modifier;
    private DescriptorPanel? previewPanel;

    private bool uiBuilt;

    public override bool IsValidForTarget(GameObject target) =>
        target.GetComponent<ReefGeneratorModifier>() != null;

    public override string GetTitle() => STRINGS.UI.BUILDINGSELECTORS.REEF_GENERATOR.EFFECT_TITLE;

    protected override void OnPrefabInit()
    {
        base.OnPrefabInit();

        if (uiBuilt)
            return;
        Build();
        uiBuilt = true;
        CatUIUtils.Clear1Px(gameObject);
    }

    public override void SetTarget(GameObject target)
    {
        base.SetTarget(target);

        modifier = target.GetComponent<ReefGeneratorModifier>();
        RefreshPreview();
    }

    public override void ClearTarget()
    {
        modifier = null;

        base.ClearTarget();
    }

    protected override void OnShow(bool show)
    {
        base.OnShow(show);

        if (!show || modifier == null)
            return;
    }

    private void Build() =>
        new PPanel("PreviewRootPanel")
        {
            Direction = PanelDirection.Vertical,
            Alignment = TextAnchor.MiddleCenter,
        }
            .AddChild(
                new PPanel("PreviewHost")
                {
                    Direction = PanelDirection.Vertical,
                    FlexSize = Vector2.right,
                }.AddOnRealize(go => previewPanel = go.AddComponent<DescriptorPanel>())
            )
            .AddOnRealize(go =>
            {
                LayoutElement layoutElement = go.AddOrGet<LayoutElement>();
                layoutElement.layoutPriority = 10;
                layoutElement.minHeight = layoutElement.preferredHeight = 50f;
                layoutElement.flexibleWidth = 0f;
            })
            .AddTo(gameObject);

    private void RefreshPreview()
    {
        if (modifier == null || previewPanel == null)
            return;

        List<Descriptor> descriptors = new();
        descriptors.Add(new("效率", ""));
        previewPanel.SetDescriptors(descriptors);
    }
}

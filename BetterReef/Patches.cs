extern alias PLib;
using System;
using System.Collections.Generic;
using System.Text;
using CatUtilLib;
using Database;
using HarmonyLib;
using PLib::PeterHan.PLib.UI;
using UnityEngine;

namespace BetterReef;

public static class Patches
{
    [HarmonyPatch]
    public static class UniversalPatches
    {
        [HarmonyPatch(typeof(Game), "OnDestroy")]
        [HarmonyPostfix]
        public static void ClearDataAfterGameDestroy()
        {
            ReefGeyserRandomizer._worldData.Clear();
            MarineDrillModifier.options.Clear();
        }
        
        [HarmonyPatch(typeof(MiscStatusItems), "CreateStatusItems")]
        [HarmonyPostfix]
        public static void PatchDynamicMiscStatusItems(MiscStatusItems __instance)
        {
            UnderwaterVentRandomizer.ModifyVanillaDynamicStrings(__instance);
        }
        
        [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
        [HarmonyPostfix]
        public static void PatchVanillaStaticMiscStatusItems()
        {
            UnderwaterVentRandomizer.ModifyVanillaStaticStrings();
        }

        [HarmonyPatch(typeof(DetailsScreen), "OnPrefabInit")]
        [HarmonyPostfix]
        public static void MountMySideScreen()
        {
            PUIUtils.AddSideScreenContent<BladeMaterialSelectSideScreen>();
        }
        
        // [HarmonyPatch(typeof(MaterialSelectionPanel), "OnPrefabInit")]
        // [HarmonyPostfix]
        // public static void CacheSelectorTemplate(MaterialSelectionPanel __instance)
        // {
        //     if (BladeMaterialSelectSideScreen.CachedSelectorTemplate == null
        //         && __instance.MaterialSelectorTemplate != null)
        //     {
        //         BladeMaterialSelectSideScreen.CachedSelectorTemplate = __instance.MaterialSelectorTemplate;
        //     }
        // }
    }
    
    [HarmonyPatch]
    public static class BreathingGeyserPatches
    {
        [HarmonyPatch(typeof(SmallReefGeyserConfig), nameof(SmallReefGeyserConfig.CreatePrefab))]
        [HarmonyPostfix]
        public static void PatchPrefab(GameObject __result)
        {
            if (__result == null) return;
            __result.GetComponent<InfoDescription>().description =
                global::STRINGS.CREATURES.SPECIES.GEYSER.SMALLREEFGEYSER.DESC
                + (Config.Instance.EnablePeriodicTides
                    ? "\n\n" + STRINGS.CREATURES.SPECIES.GEYSER.SMALLREEFGEYSER.DESC
                    : "");
            __result.AddOrGet<UserNameable>();
            __result.AddOrGet<ReefGeyserRandomizer>();
        }
        
        [HarmonyPatch(typeof(BreathingGeyser), nameof(BreathingGeyser.IsStorageFull))]
        [HarmonyPostfix]
        public static void FullVolumeCondition(BreathingGeyser.Instance smi, ref bool __result)
        {
            __result = smi.GetComponent<ReefGeyserRandomizer>().IsVolumeFull();
        }

        [HarmonyPatch(typeof(BreathingGeyser), nameof(BreathingGeyser.InitializeStates))]
        [HarmonyPostfix]
        public static void StopPstInhale(BreathingGeyser __instance)
        {
            __instance.active.inhale.pst.Enter(smi => smi.SetElementConsumerState(false));
        }
    }

    [HarmonyPatch(typeof(ReefGeneratorConfig), nameof(ReefGeneratorConfig.DoPostConfigureComplete))]
    public static class ReefGeneratorConfig_DoPostConfigureComplete_Patch
    {
        public static void Postfix(GameObject go)
        {
            if (go != null) go.AddOrGet<ReefGeneratorModifier>();
        }
    
        // [HarmonyPatch(typeof(Tinkerable), "OnCompleteWork")]
        // public static class Tinkerable_OnCompleteWork_Patch
        // {
        //     public static void Postfix(Tinkerable __instance)
        //     {
        //         if (__instance.gameObject.GetComponent<ReefGeneratorModifier>() != null) __instance.gameObject.GetComponent<ReefGeneratorModifier>().TuneupStart();
        //     }
        // }
        //
        // [HarmonyPatch(typeof(Tinkerable), "OnEffectRemoved")]
        // public static class Tinkerable_OnEffectRemoved_Patch
        // {
        //     public static void Postfix(Tinkerable __instance)
        //     {
        //         if (__instance.gameObject.GetComponent<ReefGeneratorModifier>() != null)  __instance.gameObject.GetComponent<ReefGeneratorModifier>().TuneupEnd();
        //     }
        // }
    }

    [HarmonyPatch]
    public static class UnderwaterVentPatches
    {
        [HarmonyPatch(typeof(UnderwaterVentConfig), nameof(UnderwaterVentConfig.CreatePrefab))]
        [HarmonyPostfix]
        public static void PatchPrefab(GameObject __result)
        {
            if (__result == null) return;
            __result.AddOrGet<UnderwaterVentRandomizer>();
            __result.AddOrGet<UserNameable>();
            __result.GetComponent<InfoDescription>().description = STRINGS.CREATURES.SPECIES.GEYSER.UNDERWATERVENT.DESC;
        }
        
        [HarmonyPatch(typeof(UnderwaterVent.Def), nameof(UnderwaterVent.Def.CollectDescriptors))]
        [HarmonyPrefix]
        public static bool RemoveVanillaDescriptors()
        {
            return false;
        }
        
        [HarmonyPatch(typeof(UnderwaterVent.Instance), nameof(UnderwaterVent.Instance.SpawnSolidDebri))]
        [HarmonyPostfix]
        public static void UpdateSolidEveryTime(UnderwaterVent.Instance __instance)
        {
            ref UnderwaterVent.Data data = ref __instance.def.data;
            UnderwaterVentRandomizer randomizer = __instance.GetComponent<UnderwaterVentRandomizer>();
            randomizer.UpdateSolidSet(ref data);

            GameObject marineDrill =
                Grid.Objects[Grid.PosToCell(__instance.gameObject), (int)ObjectLayer.AttachableBuilding];
            if (marineDrill == null) return;
            marineDrill.GetComponent<MarineDrillModifier>().UpdateModifier();
        }
    }

    [HarmonyPatch]
    public static class UnderwaterVentDrillPatches
    {
        [HarmonyPatch(typeof(UnderwaterVentDrillConfig), nameof(UnderwaterVentDrillConfig.DoPostConfigureComplete))]
        [HarmonyPostfix]
        public static void AttachComponent(GameObject go)
        {
            if (go != null) go.AddOrGet<MarineDrillModifier>();
        }

        [HarmonyPatch(typeof(UnderwaterVentDrill.Def), nameof(UnderwaterVentDrill.Def.CollectDescriptors))]
        [HarmonyPrefix]
        public static bool ClearVanillaTooltip()
        {
            return false;
        }
    }
    
    public static class CompatibilityPatches
    {
        [HarmonyPatch(typeof(MapOverlay.MapOverlay), "UpdateMapEntry", typeof(GameObject), typeof(object))]
        [HarmonyPatchCategory("MapOverlay Compatibility")]  // 只能在类上打
        public class MapOverlayCompatibilityPatch
        {
            [HarmonyPrefix]
            public static void MapOverlayCompatibility(GameObject go, ref object colorReference)
            {
                if (go.GetComponent<ReefGeyserRandomizer>() != null)
                    colorReference = "Small Reef Geyser";
                else if (go.GetComponent<UnderwaterVentRandomizer>() != null)
                    colorReference = "Tidal Spring";
            }
        }
    }
}
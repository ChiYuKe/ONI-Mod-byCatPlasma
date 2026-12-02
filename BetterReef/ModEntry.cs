extern alias PLib;

using System.Collections.Generic;
using CatUtilLib;
using HarmonyLib;
using KMod;
using PLib::PeterHan.PLib.Core;
using PLib::PeterHan.PLib.Options;
using UnityEngine;

namespace BetterReef;

public class ModEntry: UserMod2
{
    public override void OnLoad(Harmony harmony)
    {
        harmony.PatchAllUncategorized();
            
        PUtil.InitLibrary();
        new POptions().RegisterOptions(this, typeof(Config));
            
        LogUtil.Info($"{Name} Loaded");
    }

    public override void OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods)
    {
        LogUtil.Info("All Mods Loaded, Start Compatibility Process");
        if (CatUtils.IsModLoaded("MapOverlay"))
        {
            LogUtil.Info("Detected MapOverlay, Starting Compatibility Process...");
                
            harmony.PatchCategory("MapOverlay Compatibility");
                
            LogUtil.Info("MapOverlay Compatibility Patched");
        }
        LogUtil.Info("Compatibility Process Finished");
    }

    public static readonly bool IsDebug = true;
    public static readonly bool isAIOLoaded = CatUtils.IsModLoaded("RonivansLegacy_ChemicalProcessing");
    public static readonly string Name = "Randomize Aqua Geyser";
}
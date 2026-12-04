#region

using System;
using System.Reflection;
using HarmonyLib;

#endregion

namespace CatUtilLib;

[HarmonyPatch]
public class Patches
{
    [HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
    [HarmonyPostfix]
    public static void RegisterModLocalization()
    {
        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
        {
            if (type.Name != "STRINGS")
                continue;
            LocalizationUtil.RegisterLocalization(type);
        }
    }
}

#region

using System;
using System.Linq;
using System.Reflection;
using KMod;
using UnityEngine;

#endregion

namespace CatUtilLib
{
    public static class CatUtils
    {
        public static bool IsModLoaded(string modId)
        {
            return Global.Instance.modManager.mods.Any(mod =>
                mod.staticID == modId && mod.IsActive()
            );
        }

        public static bool HasBiome(GameObject go, string biomeId)
        {
            foreach (string biome in go.GetMyWorld().Biomes)
            {
                if (biomeId == biome)
                    return true;
            }

            return false;
        }

        public static bool HasWorldTrait(GameObject go, string traitId)
        {
            WorldContainer world = go.GetMyWorld();
            if (world == null)
                return false;
            return world.WorldTraitIds.Contains(traitId);
        }

        private static bool GetDebugState()
        {
            Type? type = asm.GetTypes().FirstOrDefault(t => typeof(UserMod2).IsAssignableFrom(t));
            if (type == null)
                return false;
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public;
            FieldInfo? field = type.GetField("IsDebug", flags);
            if (field == null || field.FieldType != typeof(bool))
                return false;
            return (bool)field.GetValue(null);
        }

        private static readonly Assembly asm = Assembly.GetExecutingAssembly();
        internal static readonly bool isDebug = GetDebugState();
    }
}

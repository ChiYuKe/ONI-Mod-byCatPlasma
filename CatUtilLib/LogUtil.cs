#region

using System;
using System.Reflection;
using System.Threading;

#endregion

namespace CatUtilLib
{
    public static class LogUtil
    {
        public static void Info(string msg)
        {
            Console.WriteLine($"{CurrentTIme()} [INFO] [{ModName}]: {msg}");
        }

        public static void Info(params ReadOnlySpan<string> msg)
        {
            foreach (string m in msg)
                Info(m);
        }

        public static void Debug(string msg)
        {
            if (CatUtils.isDebug)
                Console.WriteLine($"{CurrentTIme()} [DEBUG] [{ModName}]: {msg}");
        }

        public static void Debug(params ReadOnlySpan<string> msg)
        {
            foreach (string m in msg)
                Debug(m);
        }

        public static void Warn(string msg)
        {
            Console.Write($"{CurrentTIme()} [WARN] [{ModName}]: {msg}");
        }

        public static void Warn(params ReadOnlySpan<string> msg)
        {
            foreach (string m in msg)
                Warn(m);
        }

        public static void Error(string msg)
        {
            Console.Write($"{CurrentTIme()} [ERROR] [{ModName}]: {msg}");
        }

        public static void Error(params ReadOnlySpan<string> msg)
        {
            foreach (string m in msg)
                Error(m);
        }

        private static string CurrentTIme()
        {
            return $"[{TimeZoneInfo.ConvertTimeToUtc(System.DateTime.Now):HH:mm:ss.fff}] [{Thread.CurrentThread.ManagedThreadId}]";
        }

        public static void LogWorldTraits(int worldId)
        {
            WorldContainer world = ClusterManager.Instance.GetWorld(worldId);
            if (world == null)
                return;
            foreach (string id in world.WorldTraitIds)
                Debug($"WorldTraitId: {id}");
        }

        public static void LogBiomeTraits(int worldId)
        {
            WorldContainer world = ClusterManager.Instance.GetWorld(worldId);
            if (world == null)
                return;
            foreach (string id in world.Biomes)
                Debug($"BiomeId: {id}");
        }

        private static readonly string ModName = Assembly.GetExecutingAssembly().GetName().Name[
            ..^8
        ];
    }
}

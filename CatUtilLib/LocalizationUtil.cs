#region

using System;
using System.IO;
using System.Reflection;

#endregion

namespace CatUtilLib
{
    public static class LocalizationUtil
    {
        public static class LocalizationPatch { }

        public static void RegisterLocalization(Type root)
        {
            string modPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string transPath = Path.Combine(modPath, "Translations");
            string poPath = Path.Combine(
                transPath,
                (Localization.GetLocale()?.Code ?? "en") + ".po"
            );

            if (!Directory.Exists(transPath))
                Directory.CreateDirectory(transPath);
            Localization.RegisterForTranslation(root);
            if (CatUtils.isDebug)
                Localization.GenerateStringsTemplate(root, transPath);
            if (File.Exists(poPath))
                Localization.OverloadStrings(Localization.LoadStringsFile(poPath, false));
            LocString.CreateLocStringKeys(root, null); // 先加载再注册
        }
    }
}

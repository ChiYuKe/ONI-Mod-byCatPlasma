#region

using System.Collections.Generic;

#endregion

namespace CatUtilLib
{
    public static class StringUtil
    {
        public static void RegisterFoodStrings(string id, string name, string desc)
        {
            Strings.Add($"STRINGS.ITEMS.FOOD.{id.ToUpperInvariant()}.NAME", name);
            Strings.Add($"STRINGS.ITEMS.FOOD.{id.ToUpperInvariant()}.DESC", desc);
        }

        public static void RegisterFoodRecipeDescription(
            string id,
            Dictionary<string, string> recipeDescription
        )
        {
            foreach (string key in recipeDescription.Keys)
            {
                Strings.Add(
                    $"STRINGS.ITEMS.FOOD.{id.ToUpperInvariant()}.{key.ToUpperInvariant()}.RECIPEDESC",
                    recipeDescription[key]
                );
            }
        }

        public static string GetFoodRecipeDescKey(string id, string cookingStationId = "")
        {
            return $"STRINGS.ITEMS.FOOD.{id.ToUpper()}{(cookingStationId.Length == 0 ? "" : ".")}{cookingStationId.ToUpper()}.RECIPEDESC";
        }

        public static string GetItemNameKey(string id)
        {
            return $"STRINGS.ITEMS.{id.ToUpper()}.NAME";
        }

        public static string GetItemDescKey(string id)
        {
            return $"STRINGS.ITEMS.{id.ToUpper()}.DESC";
        }

        public static string IndentPre(int num) => $"<indent={num}em>";

        public static string IndentPst() => "</indent>";

        public static string LeftAlignPre() => "<align=left>";

        public static string LeftAlign(string s) => $"{LeftAlignPre()}{s}{AlignPst()}";

        public static string RightAlignPre() => "<align=right>";

        public static string RightAlign(string s) => $"{RightAlignPre()}{s}{AlignPst()}";

        public static string CenterAlignPre() => "<align=center>";

        public static string CenterAlign(string s) => $"{CenterAlignPre()}{s}{AlignPst()}";

        public static string AlignPst() => "</align>";

        public static string ElementIcon(SimHashes simHash) =>
            $"<sprite=\"ElementIcons\" name=\"{simHash.ToString()}\">";
    }
}

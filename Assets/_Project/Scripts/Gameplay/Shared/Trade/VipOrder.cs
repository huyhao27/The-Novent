namespace Novent.Gameplay.Shared.Trade
{
    public static class VipOrder
    {
        public const string Elonko = "fizzo";
        public const string Trumbo = "dobu";
        public const string Core = "QST-FIZZO";
        public const string Sign = "QST-DOBU";

        public static bool IsSpecialRecipe(string recipeId) => recipeId is Core or Sign;

        public static bool AcceptsQuality(string recipeId, int quality)
        {
            return recipeId == Core ? quality is >= 0 and <= 3 : recipeId == Sign && quality == 3;
        }
    }
}

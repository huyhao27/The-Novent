using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Map.Data
{
    internal static class ContentNumbers
    {
        /// <summary>The table's value, or the fallback when it has none.</summary>
        public static double NumberOr(this IContentDatabase content, double fallback, string table, string row, string field)
        {
            return content.TryNumber(table, row, field, out float value) ? Exact(value) : fallback;
        }

        /// <summary>0.8f as 0.8 and not 0.800000012, so a roll compared with it falls the same way everywhere.</summary>
        public static double Exact(float value)
        {
            return (double)(decimal)value;
        }
    }
}

using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>State names of pictures that come in several versions.</summary>
    public static class ArtVariants
    {
        private static readonly string[] s_letters = { "A", "B", "C", "D", "E", "F" };

        /// <param name="share">0–1, picks one of the first <paramref name="count"/> versions.</param>
        public static string Pick(float share, int count)
        {
            var last = Mathf.Min(count, s_letters.Length) - 1;
            return s_letters[Mathf.Clamp((int)(share * count), 0, last)];
        }
    }
}

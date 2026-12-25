namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>
    /// Numbers that belong to a thing or a place: they look random but are the same in every frame, on
    /// every machine and on every trip.
    /// </summary>
    public static class StableHash
    {
        private const uint Start = 2166136261;
        private const uint Prime = 16777619;

        /// <summary>0–1.</summary>
        public static float Share(string id)
        {
            var hash = Start;
            for (var i = 0; i < id.Length; i++)
            {
                hash = (hash ^ id[i]) * Prime;
            }
            return ToShare(hash);
        }

        /// <summary>A whole number standing for an id, to use as a column or salt without building texts.</summary>
        public static int Seed(string id)
        {
            return (int)(Share(id) * (1 << 24));
        }

        /// <summary>0–1 for a grid cell; each salt gives another, unrelated number.</summary>
        public static float Share(int column, int row, int salt)
        {
            var hash = (Start ^ (uint)column) * Prime;
            hash = (Mix(hash) ^ (uint)row) * Prime;
            hash = (Mix(hash) ^ (uint)salt) * Prime;
            return ToShare(hash);
        }

        private static float ToShare(uint hash)
        {
            return (Mix(hash) >> 8) / (float)(1 << 24);
        }

        // Without this, ids differing in the last letter get neighbouring numbers.
        private static uint Mix(uint hash)
        {
            hash = (hash ^ (hash >> 16)) * 0x85ebca6b;
            hash = (hash ^ (hash >> 13)) * 0xc2b2ae35;
            return hash ^ (hash >> 16);
        }
    }
}

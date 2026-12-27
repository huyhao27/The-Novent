using Novent.Gameplay.Shared.Looks;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A row of numbers 0–1 for things that only this machine shows.</summary>
    public sealed class DrawnShares
    {
        private readonly int _seed;
        private int _drawn;

        public DrawnShares(int seed)
        {
            _seed = seed;
        }

        public float Next()
        {
            return StableHash.Share(_drawn++, _seed, 0);
        }

        /// <summary>A whole number from the first up to and including the second.</summary>
        public int Between(int least, int most)
        {
            return least + (int)(Next() * (most - least + 1));
        }
    }
}

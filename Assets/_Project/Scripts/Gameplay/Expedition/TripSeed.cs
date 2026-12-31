namespace Novent.Gameplay.Expedition
{
    /// <summary>
    /// The map seed, from the world seed and the day: every trip of a day flies the same map. Until the
    /// mooring room works it is always the hand-picked first one.
    /// </summary>
    public static class TripSeed
    {
        public static uint For(int worldSeed, int day, bool isMoored, uint firstTripSeed)
        {
            if (!isMoored)
            {
                return firstTripSeed;
            }
            unchecked
            {
                var hash = (uint)worldSeed ^ ((uint)day * 0x9e3779b1u);
                hash = (hash ^ (hash >> 16)) * 0x85ebca6bu;
                return hash ^ (hash >> 13);
            }
        }
    }
}

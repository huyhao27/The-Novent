namespace Novent.Gameplay.Expedition
{
    /// <summary>
    /// The map seed of a trip, from the world seed and the trip number: reloading and leaving again
    /// gives the same map. The first trip of every world is the hand-picked one.
    /// </summary>
    public static class TripSeed
    {
        public static uint For(int worldSeed, int tripIndex, uint firstTripSeed)
        {
            if (tripIndex == 1)
            {
                return firstTripSeed;
            }
            unchecked
            {
                var hash = (uint)worldSeed ^ ((uint)tripIndex * 0x9e3779b1u);
                hash = (hash ^ (hash >> 16)) * 0x85ebca6bu;
                return hash ^ (hash >> 13);
            }
        }
    }
}

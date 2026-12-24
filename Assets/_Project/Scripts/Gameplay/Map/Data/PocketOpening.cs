namespace Novent.Gameplay.Map.Data
{
    /// <summary>A mouth or a room of a pocket, as the circle that has to stay clear.</summary>
    internal readonly struct PocketOpening
    {
        public PocketOpening(MapPoint center, double radius)
        {
            Center = center;
            Radius = radius;
        }

        public MapPoint Center { get; }

        public double Radius { get; }
    }
}

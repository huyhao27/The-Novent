namespace Novent.Gameplay.Map.Data
{
    internal sealed class ChunkObstacle
    {
        public string Id;
        public string Kind;
        public bool IsCircle;
        public MapPoint Center;
        public double Radius;
        public MapPoint Size;
        public double RotationDegrees;
        public double Height;

        public ChunkObstacle MovedTo(MapPoint center)
        {
            var copy = (ChunkObstacle)MemberwiseClone();
            copy.Center = center;
            return copy;
        }
    }
}

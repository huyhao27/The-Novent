namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>How much of one painted place shows, 0–1.</summary>
    public struct PaintedShares
    {
        /// <summary>The pictures around the room.</summary>
        public float Outside;

        public float Inside;

        /// <summary>The south walls, which come late and leave early.</summary>
        public float SouthWalls;
    }
}

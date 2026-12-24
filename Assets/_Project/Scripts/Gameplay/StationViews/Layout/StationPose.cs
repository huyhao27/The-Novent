using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>A place to stand and a direction to look, in plane coordinates.</summary>
    public readonly struct StationPose
    {
        public StationPose(Vector2 position, Vector2 facing)
        {
            Position = position;
            Facing = facing;
        }

        public Vector2 Position { get; }

        public Vector2 Facing { get; }
    }
}

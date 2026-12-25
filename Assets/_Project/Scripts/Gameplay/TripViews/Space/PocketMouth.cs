using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The way into a side room of the belt.</summary>
    public readonly struct PocketMouth
    {
        public PocketMouth(string pocketId, Vector2 center, Vector2 direction, float width, string reward)
        {
            PocketId = pocketId;
            Center = center;
            Direction = direction;
            Width = width;
            Reward = reward;
        }

        public string PocketId { get; }

        public Vector2 Center { get; }

        /// <summary>Unit direction into the room.</summary>
        public Vector2 Direction { get; }

        public float Width { get; }

        /// <summary>The designer's note about what lies inside.</summary>
        public string Reward { get; }

        /// <summary>Where a lamp stands on one side of the mouth.</summary>
        /// <param name="side">-1 or 1.</param>
        /// <param name="inset">u from the edge of the mouth.</param>
        public Vector2 Lamp(int side, float inset)
        {
            return Center + new Vector2(-Direction.y, Direction.x) * (side * (Width / 2f - inset));
        }
    }
}

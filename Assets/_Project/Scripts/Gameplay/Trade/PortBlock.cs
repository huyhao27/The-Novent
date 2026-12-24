using System;
using UnityEngine;

namespace Novent.Gameplay.Trade
{
    /// <summary>A machine the walker cannot pass through.</summary>
    [Serializable]
    public struct PortBlock
    {
        public string Id;
        public Vector2 Center;
        public Vector2 HalfSize;

        public PortBlock(string id, float x, float y, float halfX, float halfY)
        {
            Id = id;
            Center = new Vector2(x, y);
            HalfSize = new Vector2(halfX, halfY);
        }
    }
}

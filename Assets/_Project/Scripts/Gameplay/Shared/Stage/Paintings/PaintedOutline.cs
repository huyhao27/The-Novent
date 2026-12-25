using System;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>One closed outline of an area of the map.</summary>
    [Serializable]
    public sealed class PaintedOutline
    {
        public Vector2[] Corners;
    }
}

using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Tests.Gameplay.Gear.Fakes
{
    /// <summary>Open space with an optional wall across x = WallX.</summary>
    public sealed class FakeGeometry : IMapGeometry
    {
        public float? WallX { get; set; }
        public IReadOnlyList<MapSolid> Solids => Array.Empty<MapSolid>();
        public Rect Bounds => new(-100f, -100f, 200f, 200f);

        public SweepResult Sweep(Vector2 position, Vector2 displacement, float radius, float cornerCorrection)
        {
            return new SweepResult(position + displacement, false, Vector2.zero, null);
        }

        public Vector2 Slide(Vector2 position, Vector2 displacement, float radius) => position + displacement;
        public bool IsFree(Vector2 position, float radius) => true;
        public Vector2 NearestFree(Vector2 position, float radius) => position;
        public bool HasLineOfSight(Vector2 from, Vector2 to) => true;

        public float RayDistance(Vector2 origin, Vector2 direction, float max)
        {
            if (!WallX.HasValue || direction.x <= 0f)
            {
                return max;
            }
            var distance = (WallX.Value - origin.x) / direction.x;
            return distance >= 0f ? Mathf.Min(max, distance) : max;
        }
    }
}

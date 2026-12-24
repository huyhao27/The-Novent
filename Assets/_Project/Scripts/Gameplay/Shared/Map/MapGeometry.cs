using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>IMapGeometry over a list of solids inside a rectangle. Used by trips, the station and the port.</summary>
    public sealed class MapGeometry : IMapGeometry
    {
        public MapGeometry(IReadOnlyList<MapSolid> solids, Rect bounds)
        {
            Solids = solids;
            Bounds = bounds;
        }

        public IReadOnlyList<MapSolid> Solids { get; }

        public Rect Bounds { get; }

        public SweepResult Sweep(Vector2 position, Vector2 displacement, float radius, float cornerCorrection)
        {
            throw new NotImplementedException();
        }

        public Vector2 Slide(Vector2 position, Vector2 displacement, float radius)
        {
            throw new NotImplementedException();
        }

        public bool IsFree(Vector2 position, float radius)
        {
            throw new NotImplementedException();
        }

        public Vector2 NearestFree(Vector2 position, float radius)
        {
            throw new NotImplementedException();
        }

        public bool HasLineOfSight(Vector2 from, Vector2 to)
        {
            throw new NotImplementedException();
        }

        public float RayDistance(Vector2 origin, Vector2 direction, float max)
        {
            throw new NotImplementedException();
        }
    }
}

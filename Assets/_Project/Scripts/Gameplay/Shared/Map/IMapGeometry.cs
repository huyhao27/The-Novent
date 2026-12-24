using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>Collision and sight for one space. Pure geometry: the same answers with or without a Unity scene.</summary>
    public interface IMapGeometry
    {
        IReadOnlyList<MapSolid> Solids { get; }

        /// <summary>Hard limits of the space.</summary>
        Rect Bounds { get; }

        /// <summary>Moves a body, sliding along what it touches and rounding small corners.</summary>
        SweepResult Sweep(Vector2 position, Vector2 displacement, float radius, float cornerCorrection);

        /// <summary>Simple move-and-slide for creatures and drops.</summary>
        Vector2 Slide(Vector2 position, Vector2 displacement, float radius);

        bool IsFree(Vector2 position, float radius);

        /// <summary>Closest place the body fits, or the position itself when it already does.</summary>
        Vector2 NearestFree(Vector2 position, float radius);

        bool HasLineOfSight(Vector2 from, Vector2 to);

        /// <summary>Distance along a unit direction to the first solid, capped at max.</summary>
        float RayDistance(Vector2 origin, Vector2 direction, float max);
    }
}

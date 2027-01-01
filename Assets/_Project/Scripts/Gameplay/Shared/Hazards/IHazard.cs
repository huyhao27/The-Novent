using UnityEngine;

namespace Novent.Gameplay.Shared.Hazards
{
    /// <summary>One map hazard, for its view and for the recoil rule that must not push a player into it.</summary>
    public interface IHazard
    {
        string Id { get; }

        /// <summary>H01 drifting debris, H02 live cable, H03 vent.</summary>
        string ProfileId { get; }

        HazardPhase Phase { get; }

        bool IsPowered => true;

        /// <summary>0–1 through the current phase.</summary>
        float PhaseProgress { get; }

        Vector2 Start { get; }

        Vector2 End { get; }

        /// <summary>Where the moving part is; Start when nothing moves.</summary>
        Vector2 Position { get; }

        Vector2 PreviousPosition { get; }

        /// <summary>Half width of the strip, or radius of the moving body.</summary>
        float HalfWidth { get; }

        Vector2 DriftVelocity => Vector2.zero;

        float WarningSeconds => 0f;

        /// <summary>Distance from a point to the strip Start–End, HalfWidth to each side; negative inside.</summary>
        float DistanceTo(Vector2 point);
    }
}

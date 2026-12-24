using Novent.Gameplay.Shared.Interaction;
using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>A player outside. Each machine simulates its own flyer; others are shown from synced state.</summary>
    public interface IFlyer : IInteractionActor
    {
        /// <summary>Position one step ago, for smooth drawing.</summary>
        Vector2 PreviousPosition { get; }

        Vector2 Velocity { get; }

        /// <summary>Unit direction the body faces.</summary>
        Vector2 Facing { get; }

        FlyerState State { get; }

        bool IsInvulnerable { get; }

        float Oxygen { get; }

        float MaxOxygen { get; }

        /// <summary>Oxy lost per second right now, for the fast-drain warning.</summary>
        float OxygenDrain { get; }

        float DashCooldownRemaining { get; }

        float DashCooldown { get; }

        /// <summary>Id of the pod on the rope, or null.</summary>
        string TowedPodId { get; }

        /// <summary>Applies a hit unless invulnerable. Returns whether it landed.</summary>
        bool TakeHit(in FlyerHit hit);

        /// <summary>Returns the Oxy actually added.</summary>
        float RestoreOxygen(float amount);

        /// <summary>Moves instantly, dropping velocity, rope and holds.</summary>
        void Teleport(Vector2 position);

        /// <summary>Scales move speed while the source needs it (capture beam); 1 removes it.</summary>
        void SetSpeedMultiplier(object source, float multiplier);
    }
}

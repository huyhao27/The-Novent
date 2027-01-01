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

        Vector2 RequestPosition => Position;

        /// <summary>The part of Velocity that comes from its own thrusters, without vents, pushes and the rim.</summary>
        Vector2 OwnVelocity => Velocity;

        bool IsBraking => false;

        bool UsesHostOxygen => false;

        bool IsOutside => true;

        bool IsSuffocating => SuffocationSeconds > 0f;

        float SuffocationSeconds => 0f;

        bool IsDrilling => false;

        bool HasDrillBitten => false;

        float? RecallProgress => null;

        /// <summary>Collision radius, u.</summary>
        float Radius { get; }

        /// <summary>Unit direction the body faces.</summary>
        Vector2 Facing { get; }

        FlyerState State { get; }

        /// <summary>True when a hit reported now would be ignored (start of a dash).</summary>
        bool IsInvulnerable { get; }

        float Oxygen { get; }

        float MaxOxygen { get; }

        /// <summary>The first Oxy warning, as a share of capacity.</summary>
        float OxygenWarningRatio => 0.5f;

        /// <summary>Oxy lost per second right now, for the fast-drain warning.</summary>
        float OxygenDrain { get; }

        /// <summary>HUD marks for how hard distance, place and towing drain Oxy: 0, 1 or 2.</summary>
        int OxygenDrainMarks => 0;

        float DashCooldownRemaining { get; }

        float DashCooldown { get; }

        /// <summary>Id of the pod on the rope, or null.</summary>
        string TowedPodId { get; }

        /// <summary>
        /// Queues a hit for the flyer's next step (same simulation step when called before
        /// SimulationOrder.Player). False when it is ignored: invulnerable, or out of Oxy. Pass raw
        /// numbers: the suit and the short protection after a creature hit are applied here.
        /// </summary>
        bool TakeHit(in FlyerHit hit);

        /// <summary>
        /// Adds Oxy from a carried bottle and returns what was actually added: capped by the tank and
        /// by BottleRestoreLeft, which it uses up. The caller spends the bottle. Caches do not come
        /// through here: the flyer listens to CacheUsedEvent, and they have no cap per trip.
        /// </summary>
        float RestoreOxygen(float amount);

        /// <summary>Oxy that bottles may still give this trip (25 % of MaxOxygen in total); 0 = a bottle is useless.</summary>
        float BottleRestoreLeft { get; }

        /// <summary>Moves instantly, dropping velocity, rope and holds.</summary>
        void Teleport(Vector2 position);
    }
}

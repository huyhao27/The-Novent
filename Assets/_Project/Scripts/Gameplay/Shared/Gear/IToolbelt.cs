using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.Shared.Gear
{
    /// <summary>One player's four tool slots and what the active tool is doing.</summary>
    public interface IToolbelt
    {
        /// <summary>Four entries; slot 0 is always the Plasma Tether; null = empty.</summary>
        IReadOnlyList<string> Slots { get; }

        int ActiveIndex { get; }

        string ActiveToolId { get; }

        /// <summary>Unit direction of the tool.</summary>
        Vector2 Aim { get; }

        float Range { get; }

        AimGuide Guide => default;

        bool IsMiningToolSelected => false;

        bool HasDrillBitten => false;

        /// <summary>Adjusts a unit direction from the right stick before making the virtual cursor.</summary>
        Vector2 AssistStickAim(Vector2 origin, Vector2 direction) => direction;

        /// <summary>0–1 until the next shot.</summary>
        float CooldownRatio { get; }

        /// <summary>-1 = unlimited.</summary>
        int Ammo { get; }

        int AmmoCapacity { get; }

        /// <summary>Creature or node in the beam, or null.</summary>
        string BeamTargetId { get; }

        bool IsBeamActive { get; }

        /// <summary>0–1 capture progress on the beam target.</summary>
        float CaptureProgress { get; }

        /// <summary>0–1 of the grace period left; below 1 the beam is or was slipping, 0 = the creature escapes.</summary>
        float BeamGrace { get; }

        /// <summary>The aim is off the held creature right now, so grace runs and progress waits.</summary>
        bool IsBeamSlipping { get; }

        /// <summary>What the pointer is over, for the target ring and its reason text; null = nothing.</summary>
        string HoverTargetId { get; }

        /// <summary>Whether the active tool works on the hover target.</summary>
        Verdict HoverVerdict { get; }
    }
}

using System;
using Novent.Gameplay.Shared.DayCycle;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    [Serializable]
    public sealed class PhaseTint
    {
        public DayPhase Phase;

        [Tooltip("Laid over the picture; alpha is its strength.")]
        public Color Tint;

        public PhaseTint()
        {
        }

        public PhaseTint(DayPhase phase, float r, float g, float b, float strength)
        {
            Phase = phase;
            Tint = new Color(r, g, b, strength);
        }
    }
}

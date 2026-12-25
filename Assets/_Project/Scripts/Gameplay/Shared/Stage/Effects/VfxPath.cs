using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>One stretched effect as it is this frame.</summary>
    public struct VfxPath
    {
        public VfxDef Def;

        /// <summary>Source and goal, u on screen.</summary>
        public Vector2 From;
        public Vector2 To;

        /// <summary>0–1 of its life; stays 0 while it lasts.</summary>
        public float Progress;

        public float Time;
        public Color Color;

        /// <summary>Nothing jumps or shakes.</summary>
        public bool IsCalm;

        public Color EndColor => Def.Ramp[VfxDef.RampSteps - 1];
    }
}

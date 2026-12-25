using System;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Look and feel of the trip. Nothing here changes a rule.</summary>
    [Serializable]
    public sealed class TripViewSettings
    {
        public ViewColors Colors = new();
        public NightSettings Night = new();
        public LightSettings Light = new();
        public BackdropSettings Backdrop = new();
        public CombatViewSettings Combat = new();
        public MotionSettings Motion = new();
        public FlourishSettings Flourish = new();
        public AmbientSettings Ambient = new();
        public CoverSettings Cover = new();
        public EffectPrefabs Effects = new();
        public SceneryPiece[] Scenery = SceneryDefaults.Create();
        public MarkLook[] Marks =
        {
            new MarkLook { Kind = "DeadPod", ArtId = "POD", BoxSize = new Vector3(1.4f, 0.55f, 0.7f) }
        };

        /// <summary>Things further than this outside the picture are not drawn, u.</summary>
        public float WindowMargin = 3f;
    }
}

using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The way home: a lit strip in front of the station with buoys on both sides.</summary>
    public sealed class CorridorView : TripView
    {
        private const float LightAlpha = 0.22f;

        private readonly MarkerSet _buoys;
        private List<Vector2> _sites;

        public CorridorView(TripViewKit kit)
            : base(kit)
        {
            _buoys = new MarkerSet(kit);
        }

        public override void Refresh(in TripFrame frame)
        {
            if (!(Scene.ReturnArea is Rect corridor))
            {
                return;
            }
            var light = Kit.Settings.Colors.Corridor;
            light.a = LightAlpha;
            // Brightest at the station, so the strip itself points home.
            Kit.Shapes.AddGroundGradient(corridor, light, new Color(light.r, light.g, light.b, 0f));

            _buoys.Resize(_sites.Count);
            for (var i = 0; i < _sites.Count; i++)
            {
                var pose = Kit.Floats.Pose(FloatIds.Buoy, VisualIds.CorridorBuoy, _sites[i], frame.Time);
                var marker = Marker.Of(VisualIds.CorridorBuoy, VisualStates.Default, _sites[i]);
                marker.Height = pose.Height;
                marker.Tilt = pose.Tilt;
                _buoys.Draw(i, marker, frame.Window);
            }
        }

        protected override void OnEnter()
        {
            // Only once: after a visit to another space the spawn is no longer at the airlock.
            if (_sites == null && Scene.ReturnArea is Rect corridor)
            {
                _sites = BuoyLine.Sites(corridor, Scene.Spawn, Kit.Settings.Motion);
            }
        }

        protected override void OnLeave()
        {
            _buoys.Clear();
        }
    }
}

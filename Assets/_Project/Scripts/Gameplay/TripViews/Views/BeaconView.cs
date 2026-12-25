using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Recall beacons: dark behind a closed door, plain until found, lit once usable.</summary>
    public sealed class BeaconView : TripView
    {
        private const float RingRadius = 0.6f;
        private const float GlowRadius = 1.4f;
        private const float GlowHeight = 0.8f;
        private const float GlowAlpha = 0.22f;
        private const float PulseSpeed = 2f;

        private readonly MarkerSet _beacons;

        public BeaconView(TripViewKit kit)
            : base(kit)
        {
            _beacons = new MarkerSet(kit);
        }

        public override void Refresh(in TripFrame frame)
        {
            var colors = Kit.Settings.Colors;
            _beacons.Resize(Scene.Beacons.Count);
            for (var i = 0; i < Scene.Beacons.Count; i++)
            {
                var beacon = Scene.Beacons[i];
                var isLit = beacon.IsKnown && beacon.IsActive;
                var marker = Marker.Of(VisualIds.Beacon, isLit ? VisualStates.On : VisualStates.Off, beacon.Position);
                marker.Tint = beacon.IsActive ? Color.white : colors.Spent;
                marker.RingColor = beacon.IsActive ? colors.Beacon : colors.Locked;
                marker.RingRadius = RingRadius;
                if (_beacons.Draw(i, marker, frame.Window) && isLit)
                {
                    var glow = colors.Beacon;
                    glow.a = GlowAlpha * (0.75f + 0.25f * Mathf.Sin(Kit.Comfort.IsFlickerReduced ? 0f : frame.Time * PulseSpeed));
                    Kit.Shapes.AddGlow(beacon.Position.ToWorld(GlowHeight), GlowRadius, glow);
                }
            }
        }

        protected override void OnLeave()
        {
            _beacons.Clear();
        }
    }
}

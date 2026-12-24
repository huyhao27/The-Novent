using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Cryo pods waiting for rescue, and the rope to whoever tows one.</summary>
    public sealed class PodView : TripView
    {
        private const float RingRadius = 0.85f;
        private const float RopeHeight = 0.4f;
        private const float RopeWidth = 0.05f;
        private const float InkWidth = 0.1f;

        private readonly MarkerSet _pods;

        public PodView(TripViewKit kit)
            : base(kit)
        {
            _pods = new MarkerSet(kit);
        }

        public override void Refresh(in TripFrame frame)
        {
            var pods = Kit.Game.Pods.All;
            _pods.Resize(pods.Count);
            for (var i = 0; i < pods.Count; i++)
            {
                if (pods[i].SceneId == Scene.Id)
                {
                    Draw(i, pods[i], frame);
                }
                else
                {
                    _pods.Hide(i);
                }
            }
        }

        protected override void OnLeave()
        {
            _pods.Clear();
        }

        private void Draw(int index, IRescuePod pod, in TripFrame frame)
        {
            var position = Vector2.LerpUnclamped(pod.PreviousPosition, pod.Position, frame.Alpha);
            var pose = Kit.Floats.Pose(FloatIds.Container, pod.Id, position, frame.Time);
            var marker = Marker.Of(pod.Id, VisualStates.Default, position);
            marker.Height = pose.Height;
            marker.Tilt = pose.Tilt;
            marker.RingColor = Kit.Settings.Colors.Quest;
            marker.RingRadius = RingRadius;
            _pods.Draw(index, marker, frame.Window);
            if (pod.IsTowed)
            {
                DrawRope(pod.Id, position, frame.Alpha);
            }
        }

        private void DrawRope(string podId, Vector2 position, float alpha)
        {
            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count; i++)
            {
                if (flyers[i].TowedPodId == podId)
                {
                    var hand = Vector2.LerpUnclamped(flyers[i].PreviousPosition, flyers[i].Position, alpha).ToWorld(RopeHeight);
                    var knot = position.ToWorld(RopeHeight);
                    Kit.Shapes.AddTopLine(hand, knot, InkWidth, Kit.Settings.Colors.Ink);
                    Kit.Shapes.AddTopLine(hand, knot, RopeWidth, Kit.Settings.Colors.Rope);
                }
            }
        }
    }
}

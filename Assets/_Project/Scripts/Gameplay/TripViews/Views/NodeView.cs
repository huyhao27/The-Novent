using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Ore, ice, wreck plates, boxes and loose scrap.</summary>
    public sealed class NodeView : TripView
    {
        private const float RingAlpha = 0.55f;
        private const float LooseRing = 0.35f;
        private const float LargeRing = 0.6f;
        private const float DrillShake = 0.02f;
        private const float DrillRate = 60f;

        private readonly MarkerSet _nodes;
        private readonly MiningCracks _cracks;

        public NodeView(TripViewKit kit)
            : base(kit)
        {
            _nodes = new MarkerSet(kit);
            _cracks = new MiningCracks(kit);
        }

        public override void Dispose()
        {
            _cracks.Dispose();
        }

        public override void Refresh(in TripFrame frame)
        {
            var nodes = Scene.Nodes;
            // The boss's remains join the list during the trip.
            _nodes.Resize(nodes.Count);
            var belt = Kit.Game.Gear.Belt;
            var drilledId = belt != null && belt.IsBeamActive ? belt.BeamTargetId : null;
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (!NodeLook.IsVisible(node))
                {
                    _nodes.Hide(i);
                    _cracks.Hide(i);
                }
                else if (frame.Window.Contains(node.Position))
                {
                    Draw(i, node, node.Id == drilledId, frame);
                }
                else
                {
                    _nodes.Hide(i);
                    _cracks.Hide(i);
                }
            }
        }

        protected override void OnLeave()
        {
            _nodes.Clear();
            _cracks.Dispose();
        }

        private void Draw(int index, MapNode node, bool isDrilled, in TripFrame frame)
        {
            var state = NodeLook.StateOf(node);
            var marker = Marker.Of(node.Definition.Id, state, node.Position);
            var pose = Kit.Floats.Pose(NodeLook.FloatIdOf(node), node.Id, node.Position, frame.Time);
            marker.Height = pose.Height;
            marker.Tilt = pose.Tilt;
            if (isDrilled && !Kit.Comfort.IsMotionReduced)
            {
                marker.Position.x += Mathf.Sin(frame.Time * DrillRate) * DrillShake;
            }
            if (node.IsDone)
            {
                marker.Tint = Kit.Settings.Colors.Spent;
            }
            else
            {
                marker.RingColor = Kit.Settings.Colors.Pickup;
                marker.RingColor.a = RingAlpha;
                marker.RingRadius = node.Definition.Kind == NodeLook.LooseKind ? LooseRing : LargeRing;
            }
            if (_nodes.Draw(index, marker, frame.Window))
            {
                _cracks.Draw(index, node, state, marker.Position, marker.Height, marker.Tilt, frame.Time);
            }
            else
            {
                _cracks.Hide(index);
            }
        }
    }
}

using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Signs of life in the surroundings: glinting ore, beacons, gas at the airlock.</summary>
    public sealed class SceneEffectsView : TripView
    {
        private const float GlintSeconds = 2.5f;
        private const float GlintSpread = 1.5f;
        private const float GlintReach = 0.6f;
        private const float GlintHeight = 0.35f;
        private const float PingSeconds = 2.4f;
        private const float FloorHeight = 0.05f;
        private const float BeaconTop = 1.1f;
        private const float BodyHeight = 0.6f;
        private const float RecallDone = 0.95f;
        private const float VentHeight = 0.3f;
        private const float VentStrength = 0.6f;
        // Half the width of the station's airlock and of Cinder's inner door, u.
        private const float StationVent = 2f;
        private const float InnerVent = 1.2f;

        private readonly List<Beat> _nodes = new();
        private readonly List<Beat> _beacons = new();
        private bool _hasDeparted;
        private bool _isArriving;
        private float _recall;

        public SceneEffectsView(TripViewKit kit)
            : base(kit)
        {
            EventBus<BeaconFoundEvent>.Subscribe(HandleBeaconFound);
        }

        public override void Refresh(in TripFrame frame)
        {
            if (_isArriving && Kit.Game.Flyers.Local != null)
            {
                _isArriving = false;
                Vent(_hasDeparted ? InnerVent : StationVent);
                _hasDeparted = true;
            }

            Glint(frame);
            Ping(frame);
            Recall(frame.DeltaTime);
        }

        public override void Dispose()
        {
            EventBus<BeaconFoundEvent>.Unsubscribe(HandleBeaconFound);
        }

        protected override void OnEnter()
        {
            _isArriving = true;
            _recall = 0f;
            foreach (var node in Scene.Nodes)
            {
                var share = StableHash.Share(node.Id);
                _nodes.Add(new Beat(share, GlintSeconds + GlintSpread * share));
            }

            foreach (var beacon in Scene.Beacons)
            {
                _beacons.Add(new Beat(StableHash.Share(beacon.Id), PingSeconds));
            }
        }

        protected override void OnLeave()
        {
            _nodes.Clear();
            _beacons.Clear();
        }

        private void Vent(float reach)
        {
            var facing = Kit.Game.Flyers.Local.Facing;
            var side = new Vector2(-facing.y, facing.x);
            var args = VfxArgs.Default;
            args.Strength = VentStrength;
            for (var i = 0; i < 2; i++)
            {
                Kit.Vfx.Emit(VfxEvents.AirlockVent, null, null, (Kit.LocalPosition + side * reach).ToWorld(VentHeight),
                    (Kit.LocalPosition + side * (reach + 1f)).ToWorld(VentHeight), args);
                side = -side;
            }
        }

        private void Glint(in TripFrame frame)
        {
            var belt = Kit.Game.Gear.Belt;
            var minedId = belt != null && belt.IsBeamActive ? belt.BeamTargetId : null;
            for (var i = 0; i < _nodes.Count; i++)
            {
                var beat = _nodes[i];
                var isDue = beat.Step(frame.Time);
                _nodes[i] = beat;
                var node = Scene.Nodes[i];
                if (isDue && !node.IsDone && node.Definition.Kind == NodeLook.MinedKind && node.Id != minedId &&
                    frame.Window.Contains(node.Position))
                {
                    // Another spot of its face each time.
                    var x = StableHash.Share(i, beat.Count, 1);
                    var y = StableHash.Share(i, beat.Count, 2);
                    var offset = new Vector2(x - 0.5f, y - 0.5f) * GlintReach;
                    Kit.Vfx.Emit(VfxEvents.NodeGlint, null, null, (node.Position + offset).ToWorld(GlintHeight * (1f + x)));
                }
            }
        }

        private void Ping(in TripFrame frame)
        {
            for (var i = 0; i < _beacons.Count; i++)
            {
                var beat = _beacons[i];
                var isDue = beat.Step(frame.Time);
                _beacons[i] = beat;
                var beacon = Scene.Beacons[i];
                if (isDue && beacon.IsActive && frame.Window.Contains(beacon.Position))
                {
                    Kit.Vfx.Emit(VfxEvents.BeaconPing, null, null, beacon.Position.ToWorld(FloorHeight));
                }
            }
        }

        private void Recall(float deltaTime)
        {
            var body = Kit.LocalPosition.ToWorld(BodyHeight);
            if (Kit.Game.Interactions?.Hold is { } hold && hold.Option.Kind == InteractionKinds.Recall)
            {
                _recall = hold.Progress;
                Kit.Vfx.Sustain(VfxEvents.RecallHold, null, null, PlaceOf(hold.Option).ToWorld(BeaconTop), body, deltaTime, VfxArgs.Default);
                return;
            }

            if (_recall > 0f && _recall < RecallDone)
            {
                Kit.Vfx.Emit(VfxEvents.RecallCancel, null, null, body);
            }

            _recall = 0f;
        }

        private Vector2 PlaceOf(in InteractionOption option)
        {
            for (var i = 0; i < Scene.Beacons.Count; i++)
            {
                if (Scene.Beacons[i].Id == option.TargetId)
                {
                    return Scene.Beacons[i].Position;
                }
            }

            return option.Position;
        }

        private void HandleBeaconFound(BeaconFoundEvent e)
        {
            for (var i = 0; Scene != null && i < Scene.Beacons.Count; i++)
            {
                if (Scene.Beacons[i].Id == e.BeaconId)
                {
                    Kit.Vfx.Emit(VfxEvents.BeaconFound, null, null, Scene.Beacons[i].Position.ToWorld(FloorHeight));
                }
            }
        }

        // Things of one kind come round at their own moments.
        private struct Beat
        {
            private readonly float _share;
            private readonly float _seconds;
            private bool _isKnown;

            public Beat(float share, float seconds)
            {
                _share = share;
                _seconds = seconds;
                _isKnown = false;
                Count = 0;
            }

            public int Count { get; private set; }

            public bool Step(float time)
            {
                var count = Mathf.FloorToInt(time / _seconds + _share);
                var isDue = _isKnown && count != Count;
                _isKnown = true;
                Count = count;
                return isDue;
            }
        }
    }
}

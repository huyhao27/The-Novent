using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Shadows out in the painted belt: straight below everything that floats, on the floor, on a drifting piece
    /// or on a hull under a hole.
    /// </summary>
    public sealed class BeltShadowView : TripView
    {
        // Below the layers' haze, in front of anything the shadow may fall on there.
        private const float OverLayer = 0.5f;
        private const float WidestSolid = 6f;
        private const float BoxShare = 1.5f;

        private static readonly string[] s_flyers = { "flyer:0", "flyer:1", "flyer:2", "flyer:3" };

        private readonly List<Solid> _solids = new();
        private readonly LiveViews<string, ReceiverBlend> _blends = new(_ => new ReceiverBlend(), _ => { });
        private readonly BackdropLayer _layer;
        private readonly SceneLightDef _mooring;
        private bool _isPainted;

        public BeltShadowView(TripViewKit kit)
            : base(kit)
        {
            _layer = new BackdropLayer(kit.Settings.Backdrop, kit.Layers, 0);
            kit.Lights.TryGet(PaintedIds.Mooring, out _mooring);
        }

        public override void Refresh(in TripFrame frame)
        {
            if (!_isPainted || !Kit.Comfort.HasLights)
            {
                return;
            }

            _blends.Begin();
            foreach (var solid in _solids)
            {
                Cast(solid.Id, solid.Position, solid.Width, false, frame);
            }

            var animals = Kit.Game.Creatures.Active;
            for (var i = 0; i < animals.Count; i++)
            {
                if (!animals[i].Id.StartsWith(GameIds.Boss, StringComparison.Ordinal))
                {
                    Cast(animals[i].Id, Between(animals[i].PreviousPosition, animals[i].Position, frame), animals[i].HitRadius * 2f, false, frame);
                }
            }

            CastThings(frame);
            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count; i++)
            {
                var place = Between(flyers[i].PreviousPosition, flyers[i].Position, frame);
                var receiver = Cast(FlyerKey(i), place, Kit.Settings.Ambient.ShadowWidth, true, frame, flyers[i]);
                if (flyers[i] == Kit.Game.Flyers.Local)
                {
                    DropLine.Add(Kit, place, receiver.Kind != ReceiverKind.None, Kit.Layers.Shadow.SpotUnder(place, receiver.Depth), receiver.Depth, i);
                }
            }

            _blends.End();
        }

        protected override void OnEnter()
        {
            _isPainted = Scene.Id == SceneIds.Belt && Kit.Paintings.Load(PaintedIds.Channels) != null;
            if (!_isPainted)
            {
                return;
            }

            var mooring = Kit.Paintings.Load(PaintedIds.Mooring);
            foreach (var solid in Scene.Geometry.Solids)
            {
                // A painted thing has its shadow in the painting.
                if (mooring == null || Array.IndexOf(mooring.Replaces, solid.Id) < 0)
                {
                    var width = solid.IsCircle ? solid.Radius * 2f : Mathf.Min(solid.Size.x, solid.Size.y) * BoxShare;
                    _solids.Add(new Solid { Id = solid.Id, Position = solid.Center, Width = Mathf.Min(WidestSolid, width) });
                }
            }
        }

        protected override void OnLeave()
        {
            _solids.Clear();
            _blends.Clear();
        }

        private static string FlyerKey(int seat)
        {
            return s_flyers[seat % s_flyers.Length];
        }

        private static Vector2 Between(Vector2 before, Vector2 now, in TripFrame frame)
        {
            return Vector2.LerpUnclamped(before, now, frame.Alpha);
        }

        private void CastThings(in TripFrame frame)
        {
            var width = Kit.Settings.Ambient.ThingShadowWidth;
            for (var i = 0; i < Scene.Nodes.Count; i++)
            {
                if (!Scene.Nodes[i].IsDone)
                {
                    Cast(Scene.Nodes[i].Id, Scene.Nodes[i].Position, width, false, frame);
                }
            }

            for (var i = 0; i < Scene.Beacons.Count; i++)
            {
                Cast(Scene.Beacons[i].Id, Scene.Beacons[i].Position, width, false, frame);
            }

            for (var i = 0; i < Scene.Caches.Count; i++)
            {
                Cast(Scene.Caches[i].Id, Scene.Caches[i].Position, width, false, frame);
            }

            var pods = Kit.Game.Pods.All;
            for (var i = 0; i < pods.Count; i++)
            {
                if (pods[i].SceneId == Scene.Id)
                {
                    Cast(pods[i].Id, Between(pods[i].PreviousPosition, pods[i].Position, frame), width, false, frame);
                }
            }

            var hazards = Kit.Game.Hazards.Active;
            for (var i = 0; i < hazards.Count; i++)
            {
                if (hazards[i].ProfileId == HazardView.Debris && hazards[i].Phase == HazardPhase.Active)
                {
                    Cast(hazards[i].Id, Between(hazards[i].PreviousPosition, hazards[i].Position, frame), hazards[i].HalfWidth * 2f, false, frame);
                }
            }
        }

        private ShadowReceiver Cast(string id, Vector2 place, float width, bool isPerson, in TripFrame frame, object shadowKey = null)
        {
            if (!frame.Window.Contains(place, width))
            {
                return default;
            }

            var numbers = Kit.Layers.Shadow;
            var receiver = ShadowReceiver.Under(place, numbers, Kit.Drifting, Kit.Gaps);
            var blend = _blends.Use(id);
            blend.Step(receiver, frame.DeltaTime, numbers.BlendSeconds);
            Kit.ShadowHeights.TryGetValue(id, out var height);
            Draw(blend.Before, blend.BeforeWeight, place, width, isPerson, frame, shadowKey ?? id, height);
            Draw(blend.Now, blend.NowWeight, place, width, isPerson, frame, shadowKey ?? id, height);
            return receiver;
        }

        private void Draw(in ShadowReceiver receiver, float weight, Vector2 place, float width, bool isPerson, in TripFrame frame, object shadowKey, float height)
        {
            var numbers = Kit.Layers.Shadow;
            if (receiver.Kind == ReceiverKind.None || weight <= 0f || !numbers.Reaches(receiver.Depth))
            {
                return;
            }

            var isFloor = receiver.Kind == ReceiverKind.Floor;
            if (receiver.Kind != ReceiverKind.Debris && _mooring != null)
            {
                // The lamps of the mooring throw shadows of their own.
                weight *= 1f - Kit.Lighting.Places.WeightOf(_mooring);
            }

            var spot = numbers.SpotUnder(place, receiver.Depth);
            var batch = isFloor ? Kit.Haze : Kit.Fog;
            var center = isFloor
                ? IsoView.UnderHeight(spot, receiver.Depth).ToWorld(ShapeBatch.GroundHeight)
                : ParallaxMath.OnSheet(frame.Window.Focus, IsoView.ToScreen(spot - frame.Window.Focus, -receiver.Depth),
                    _layer.HazeDepth(frame.Window.HalfView.y) - OverLayer);
            if (isPerson && (Kit.IsNight || receiver.Kind == ReceiverKind.Hull))
            {
                var glow = Kit.Settings.Night.ShadowGlowColor;
                glow.a *= weight;
                batch.AddSoftEllipse(center, Vector2.one * Kit.Settings.Night.ShadowGlowRadius, 0f, glow);
            }

            var settings = Kit.Settings.Ambient;
            var depth = numbers.LookDepth(receiver.Depth, height, receiver.Kind == ReceiverKind.Hull);
            var size = numbers.SizeAt(depth);
            var alpha = numbers.AlphaAt(depth) * weight;
            var blur = numbers.BlurAt(depth);
            var way = _mooring != null && _mooring.HasSun ? _mooring.SunDirection : numbers.OffsetPerDepth.normalized;
            var screenOffset = IsoView.ToScreen(spot - place);
            var baseCenter = center - IsoView.Right * screenOffset.x - IsoView.Up * screenOffset.y;
            var hasShape = Kit.ActorShadows.Drop(shadowKey, baseCenter, way, numbers.OffsetPerDepth.magnitude * receiver.Depth,
                size, Mathf.Min(0.75f, alpha * (isPerson ? 1.5f : 1.2f)), blur, isFloor);
            if (hasShape && !isPerson)
            {
                return;
            }

            alpha *= isPerson ? 1f : isFloor ? settings.ThingShadowOnFloor : settings.ThingShadowBelow;
            var half = width * size * (hasShape ? 0.25f : 0.5f);
            batch.AddBlurredEllipse(center, new Vector2(half, half * IsoView.Squash * (hasShape ? 0.7f : 1f)), blur, alpha);
        }

        private struct Solid
        {
            public string Id;
            public Vector2 Position;
            public float Width;
        }
    }
}

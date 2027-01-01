using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Shadows of the crew on the scattered wreckage of a belt without paintings, with a line down to the local
    /// player's. BeltShadowView does it for a painted belt.
    /// </summary>
    public sealed class DropShadowView : TripView
    {
        // Only the two nearest layers lie close enough to catch a shadow.
        private const int Receivers = 2;
        // A painted wreck covers about this share of its picture's half size.
        private const float PieceShare = 0.8f;
        private const float PieceReach = 6f;

        private readonly List<BackdropLayer> _layers = new();
        private readonly SceneLightDef _mooring;
        private bool _isPainted;

        public DropShadowView(TripViewKit kit)
            : base(kit)
        {
            kit.Lights.TryGet(PaintedIds.Mooring, out _mooring);
            for (var i = 0; i < Mathf.Min(Receivers, kit.Settings.Backdrop.Layers.Length); i++)
            {
                _layers.Add(new BackdropLayer(kit.Settings.Backdrop, kit.Layers, i));
            }
        }

        public override void Refresh(in TripFrame frame)
        {
            if (_isPainted || Scene.Id != SceneIds.Belt || !Kit.Comfort.HasLights)
            {
                return;
            }

            var time = Kit.Comfort.IsMotionReduced ? 0f : frame.Time;
            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count; i++)
            {
                var place = Vector2.LerpUnclamped(flyers[i].PreviousPosition, flyers[i].Position, frame.Alpha);
                if (!frame.Window.Contains(place))
                {
                    continue;
                }

                var isFound = TryFindBelow(place, frame, time, out var depth, out var pushBack);
                var spot = Kit.Layers.Shadow.SpotUnder(place, depth);
                if (isFound)
                {
                    DrawShadow(flyers[i], place, spot, depth, pushBack, Kit.Settings.Ambient.ShadowWidth, 0f, true);
                }

                if (flyers[i] == Kit.Game.Flyers.Local)
                {
                    DropLine.Add(Kit, place, isFound, spot, depth, i);
                }
            }

            var animals = Kit.Game.Creatures.Active;
            for (var i = 0; i < animals.Count; i++)
            {
                var animal = animals[i];
                if (!Kit.ShadowHeights.TryGetValue(animal.Id, out var height))
                {
                    continue;
                }
                var place = Vector2.LerpUnclamped(animal.PreviousPosition, animal.Position, frame.Alpha);
                if (TryFindBelow(place, frame, time, out var depth, out var pushBack))
                {
                    DrawShadow(animal.Id, place, Kit.Layers.Shadow.SpotUnder(place, depth), depth, pushBack,
                        animal.HitRadius * 2f, height, false);
                }
            }
        }

        protected override void OnEnter()
        {
            _isPainted = Scene.Id == SceneIds.Belt && Kit.Paintings.Load(PaintedIds.Channels) != null;
        }

        private bool TryFindBelow(Vector2 place, in TripFrame frame, float time, out float depth, out float pushBack)
        {
            depth = float.PositiveInfinity;
            pushBack = 0f;
            for (var i = 0; i < _layers.Count; i++)
            {
                var found = DepthIn(i, place, frame.Window.Focus, time);
                if (found < depth)
                {
                    depth = found;
                    pushBack = _layers[i].PushBack;
                }
            }

            return !float.IsPositiveInfinity(depth);
        }

        private float DepthIn(int index, Vector2 place, Vector2 focus, float time)
        {
            var layer = _layers[index];
            var parallax = layer.Numbers.Parallax;
            var art = Kit.Settings.Backdrop.LayerArtSize[Mathf.Min(index, Kit.Settings.Backdrop.LayerArtSize.Length - 1)];
            // Where the layer itself lies under the place.
            var inLayer = place - focus * (1f - parallax);
            var from = Vector2Int.FloorToInt((inLayer - Vector2.one * PieceReach) / layer.CellSize);
            var to = Vector2Int.FloorToInt((inLayer + Vector2.one * PieceReach) / layer.CellSize);
            var keep = Kit.IsNight ? Kit.Settings.Night.BackdropKeep : 1f;
            var nearest = float.PositiveInfinity;
            for (var x = from.x; x <= to.x; x++)
            {
                for (var y = from.y; y <= to.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    var cellPlace = (Vector2)cell * (layer.CellSize / parallax);
                    if (!ParallaxPiece.TryOf(layer.Look, layer.Numbers, index, cell, layer.CellSize,
                        layer.DensityAt(cellPlace, Kit.Space.IsMooring(cellPlace)), keep, out var piece))
                    {
                        continue;
                    }

                    var depth = -piece.Height;
                    if (depth >= nearest || !Kit.Layers.Shadow.Reaches(depth))
                    {
                        continue;
                    }

                    // The picture stands on its foot point, so its middle is half its height further up.
                    var offset = IsoView.ToScreen(Kit.Layers.Shadow.SpotUnder(inLayer, depth) - piece.Position - layer.Drift(time, piece.Phase));
                    var half = art * (piece.Scale / 2f);
                    if (Mathf.Pow(offset.x / half.x, 2f) + Mathf.Pow((offset.y - half.y) / half.y, 2f) < PieceShare * PieceShare)
                    {
                        nearest = depth;
                    }
                }
            }

            return nearest;
        }

        private void DrawShadow(object key, Vector2 place, Vector2 spot, float depth, float pushBack, float width, float height, bool isPerson)
        {
            var numbers = Kit.Layers.Shadow;
            var look = numbers.LookDepth(depth, height, false);
            var size = numbers.SizeAt(look);
            var alpha = numbers.AlphaAt(look);
            var blur = numbers.BlurAt(look);
            var way = _mooring != null && _mooring.HasSun ? _mooring.SunDirection : numbers.OffsetPerDepth.normalized;
            var hasShape = Kit.ActorShadows.Drop(key, IsoView.PushBack(place.ToWorld(-depth), pushBack / 2f), way,
                numbers.OffsetPerDepth.magnitude * depth, size, Mathf.Min(0.75f, alpha * (isPerson ? 1.5f : 1.2f)), blur, false);
            if (hasShape && !isPerson)
            {
                return;
            }

            var half = width * size * (hasShape ? 0.25f : 0.5f);
            var center = IsoView.PushBack(spot.ToWorld(-depth), pushBack / 2f);
            Kit.Fog.AddBlurredEllipse(center, new Vector2(half, half * IsoView.Squash * (hasShape ? 0.7f : 1f)), blur,
                alpha * (isPerson ? 1f : Kit.Settings.Ambient.ThingShadowBelow));
        }
    }
}

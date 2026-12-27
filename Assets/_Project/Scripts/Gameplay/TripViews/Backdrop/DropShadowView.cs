using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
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
        private bool _isPainted;

        public DropShadowView(TripViewKit kit)
            : base(kit)
        {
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
                    DrawShadow(spot, depth, pushBack);
                }

                if (flyers[i] == Kit.Game.Flyers.Local)
                {
                    DropLine.Add(Kit, place, isFound, spot, depth, i);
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

        private void DrawShadow(Vector2 spot, float depth, float pushBack)
        {
            var numbers = Kit.Layers.Shadow;
            var half = Kit.Settings.Ambient.ShadowWidth * numbers.SizeAt(depth) / 2f;
            // In front of the layer it falls on and of the haze over it.
            var center = IsoView.PushBack(spot.ToWorld(-depth), pushBack / 2f);
            Kit.Fog.AddSoftEllipse(center, new Vector2(half, half * IsoView.Squash), 0f, new Color(0f, 0f, 0f, numbers.AlphaAt(depth)));
        }
    }
}

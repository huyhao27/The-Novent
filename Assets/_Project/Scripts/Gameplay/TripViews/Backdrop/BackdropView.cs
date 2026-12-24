using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Space outside: the sky, layers of drifting wreckage below the play plane, and dust.</summary>
    public sealed class BackdropView : TripView
    {
        // Largest background picture, so none pops in at the edge of the screen.
        private const float PieceReach = 6f;
        private const float DriftSpeed = 0.25f;
        private const int DustSalt = 1000;

        private readonly List<LiveViews<Vector2Int, ISpriteView>> _layers = new();
        private ISpriteView _sky;

        public BackdropView(TripViewKit kit)
            : base(kit)
        {
            foreach (var _ in kit.Settings.Backdrop.Layers)
            {
                _layers.Add(new LiveViews<Vector2Int, ISpriteView>(_ => kit.Sprites.Rent(), kit.Sprites.Return));
            }
        }

        public override void Refresh(in TripFrame frame)
        {
            if (Scene.Id != SceneIds.Belt)
            {
                return;
            }
            if (_sky != null)
            {
                PlaceSky(frame);
            }
            for (var i = 0; i < _layers.Count; i++)
            {
                DrawLayer(i, frame);
            }
            DrawDust(frame);
        }

        protected override void OnEnter()
        {
            var id = Kit.Settings.Backdrop.SkyId;
            if (Scene.Id == SceneIds.Belt && Kit.HasArt(id, VisualStates.Default))
            {
                _sky = Kit.Sprites.Rent();
                _sky.Show(id, VisualStates.Default);
                _sky.SetTint(Kit.BackdropTint(Color.white));
            }
        }

        protected override void OnLeave()
        {
            if (_sky != null)
            {
                Kit.Sprites.Return(_sky);
                _sky = null;
            }
            foreach (var layer in _layers)
            {
                layer.Clear();
            }
        }

        private void PlaceSky(in TripFrame frame)
        {
            var settings = Kit.Settings.Backdrop;
            var fit = SkyFit.Of(settings, frame.Window.Focus, frame.Window.HalfView, Scene.Geometry.Bounds.center);
            var center = frame.Window.Focus.ToWorld() + IsoView.Right * fit.Offset.x + IsoView.Up * fit.Offset.y;
            var place = IsoView.PushBack(center, settings.SkyPushBack);
            _sky.SetScale(fit.Scale);
            _sky.SetPosition(place.ToPlane(), place.y);
        }

        private void DrawLayer(int index, in TripFrame frame)
        {
            var settings = Kit.Settings.Backdrop;
            var layer = settings.Layers[index];
            var views = _layers[index];
            var focus = frame.Window.Focus;
            var middle = ParallaxMath.LayerFocus(focus, layer.Parallax);
            var reach = frame.Window.Reach + PieceReach;
            var from = Vector2Int.FloorToInt((middle - new Vector2(reach, reach)) / layer.CellSize);
            var to = Vector2Int.FloorToInt((middle + new Vector2(reach, reach)) / layer.CellSize);
            var tint = Kit.BackdropTint(layer.Tint);
            var keep = Kit.IsNight ? Kit.Settings.Night.BackdropKeep : 1f;

            views.Begin();
            for (var x = from.x; x <= to.x; x++)
            {
                var way = Mathf.Clamp01(x * layer.CellSize / (settings.SkyTravel * layer.Parallax));
                var density = Mathf.Lerp(layer.NearDensity, layer.FarDensity, way);
                for (var y = from.y; y <= to.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!ParallaxPiece.TryOf(layer, index, cell, density, keep, out var piece))
                    {
                        continue;
                    }
                    var angle = frame.Time * DriftSpeed + piece.Phase * Mathf.PI * 2f;
                    var drift = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * layer.Drift;
                    var plane = ParallaxMath.ToPlane(piece.Position + drift, focus, layer.Parallax);
                    if (!frame.Window.Contains(plane, PieceReach))
                    {
                        continue;
                    }
                    var place = ParallaxMath.Behind(plane, piece.Height, settings.LayerPushBack);
                    var view = views.Use(cell);
                    view.Show(layer.ArtId, ArtVariants.Pick(piece.ArtShare, layer.Variants));
                    view.SetScale(piece.Scale);
                    view.SetTint(tint);
                    view.SetPosition(place.ToPlane(), place.y);
                }
            }
            views.End();
        }

        private void DrawDust(in TripFrame frame)
        {
            var settings = Kit.Settings.Backdrop;
            var focus = frame.Window.Focus;
            var reach = frame.Window.Reach;
            var from = Vector2Int.FloorToInt((focus - new Vector2(reach, reach)) / settings.DustCell);
            var to = Vector2Int.FloorToInt((focus + new Vector2(reach, reach)) / settings.DustCell);
            var color = Kit.Settings.Colors.Dust;
            for (var x = from.x; x <= to.x; x++)
            {
                for (var y = from.y; y <= to.y; y++)
                {
                    var side = StableHash.Share(x, y, DustSalt);
                    var depth = StableHash.Share(x, y, DustSalt + 1);
                    var size = StableHash.Share(x, y, DustSalt + 2);
                    var angle = frame.Time * DriftSpeed + side * Mathf.PI * 2f;
                    var place = (new Vector2(x, y) + new Vector2(side, depth)) * settings.DustCell
                        + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle * 0.7f)) * settings.DustDrift;
                    if (frame.Window.Contains(place))
                    {
                        color.a = settings.DustAlpha * (0.5f + size);
                        Kit.Shapes.AddSquare(place.ToWorld(), Mathf.Lerp(settings.DustMinSize, settings.DustMaxSize, size), color);
                    }
                }
            }
        }
    }
}

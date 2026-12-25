using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Space outside: the sky, layers of drifting wreckage below the play plane, the haze between them and
    /// dust. The further from Ember, the darker.
    /// </summary>
    public sealed class BackdropView : TripView
    {
        // Largest background picture, so none pops in at the edge of the screen.
        private const float PieceReach = 6f;
        private const float SpeckRate = 0.25f;
        private const int SpeckSalt = 1000;
        private const float SpeckBaseShare = 0.4f;
        // Mid dust that fills every speck cell.
        private const float FullSpeckDust = 0.1f;
        private const float VignetteClear = 0.9f;
        // Between the camera and the tallest solid.
        private const float NearSheet = -39f;
        private static readonly Color s_vignette = new Color32(2, 3, 12, 255);

        private readonly List<BackdropLayer> _layers = new();
        private readonly List<LiveViews<Vector2Int, ISpriteView>> _pictures = new();
        private readonly SkyPainter _painter = new();
        private bool _isPainted;

        public BackdropView(TripViewKit kit)
            : base(kit)
        {
            for (var i = 0; i < kit.Settings.Backdrop.Layers.Length; i++)
            {
                _layers.Add(new BackdropLayer(kit.Settings.Backdrop, kit.Layers, i));
                _pictures.Add(new LiveViews<Vector2Int, ISpriteView>(_ => kit.Scenery.Rent(), kit.Scenery.Return));
            }
        }

        public override void Refresh(in TripFrame frame)
        {
            if (Scene.Id != SceneIds.Belt)
            {
                return;
            }

            Kit.Space.Update(frame.Window.Focus, Kit.Comfort);
            // Everything drifting in the background stands still while motion is reduced.
            var time = Kit.Comfort.IsMotionReduced ? 0f : frame.Time;
            PaintSky(frame, time);
            // A painted belt brings its own wreckage; two sets would only hide each other.
            for (var i = 0; i < _layers.Count && !_isPainted; i++)
            {
                DrawLayer(i, frame, time);
            }

            PaintHaze(frame, time);
            DrawSpecks(frame, time);
        }

        protected override void OnEnter()
        {
            _isPainted = Scene.Id == SceneIds.Belt && Kit.Paintings.Load(PaintedIds.Channels) != null;
        }

        protected override void OnLeave()
        {
            foreach (var layer in _pictures)
            {
                layer.Clear();
            }
        }

        private void PaintSky(in TripFrame frame, float time)
        {
            ref readonly var mood = ref Kit.Space.Mood;
            var settings = Kit.Settings.Backdrop;
            Begin(Kit.Sky, frame, NearSheet);
            _painter.Sheet(Color.black, Color.black, mood.SceneryDark);
            Begin(Kit.Sky, frame, settings.SkyPushBack);
            _painter.Sheet(mood.SkyTop, mood.SkyBottom, 1f);
            _painter.Clouds(Scroll(frame, settings.NebulaParallax, time, 0.009f), mood.NebulaColor, mood.Nebula);
            _painter.Stars(Scroll(frame, settings.SkyParallax, time, 0.023f), mood.Stars);
        }

        // Furthest first: haze over a layer also covers everything behind it.
        private void PaintHaze(in TripFrame frame, float time)
        {
            ref readonly var mood = ref Kit.Space.Mood;
            for (var i = _layers.Count - 1; i >= 0; i--)
            {
                var layer = _layers[i];
                Begin(Kit.Fog, frame, ParallaxMath.FrontOf(layer.PushBack, layer.Numbers.MaxHeight, frame.Window.HalfView.y));
                _painter.Sheet(mood.SkyTop, mood.SkyBottom, layer.HazeOf(i == 0 ? mood.FogL2 : i == 1 ? mood.FogL3 : mood.FogL4));
                if (i < _layers.Count - 1)
                {
                    _painter.Sheet(Color.black, Color.black, mood.DepthDark);
                }
            }

            if (Kit.IsNight)
            {
                _painter.Sheet(Kit.Settings.Night.Color, Kit.Settings.Night.Color, 1f - mood.NightFactor);
            }

            _painter.Dust(Scroll(frame, 0.92f, time, 0.046f), 1f, mood.DustColor, mood.DustBack, Vector2.zero, 0f);
            _painter.Dust(Scroll(frame, 1f, time, 0.074f), 1.35f, mood.DustColor, mood.DustMid, Vector2.zero, 0f);
            _painter.Vignette(s_vignette, mood.Vignette, VignetteClear);

            Begin(Kit.Shapes, frame, NearSheet);
            _painter.Dust(Scroll(frame, 1.3f, time, 0.13f), 1.9f, mood.DustColor, mood.DustFront,
                IsoView.ToScreen(Kit.LocalPosition - frame.Window.Focus), Kit.Settings.Backdrop.FrontDustHole);
        }

        private void Begin(ShapeBatch batch, in TripFrame frame, float depth)
        {
            _painter.Begin(batch, IsoView.PushBack(frame.Window.Focus.ToWorld(), depth), frame.Window.HalfView + Vector2.one);
        }

        private static Vector2 Scroll(in TripFrame frame, float parallax, float time, float speed)
        {
            return IsoView.ToScreen(frame.Window.Focus) * parallax + new Vector2(time * speed, 0f);
        }

        private void DrawLayer(int index, in TripFrame frame, float time)
        {
            var layer = _layers[index];
            var views = _pictures[index];
            var parallax = layer.Numbers.Parallax;
            var focus = frame.Window.Focus;
            var middle = ParallaxMath.LayerFocus(focus, parallax);
            var reach = frame.Window.Reach + PieceReach;
            var from = Vector2Int.FloorToInt((middle - new Vector2(reach, reach)) / layer.CellSize);
            var to = Vector2Int.FloorToInt((middle + new Vector2(reach, reach)) / layer.CellSize);
            var keep = Kit.IsNight ? Kit.Settings.Night.BackdropKeep : 1f;
            views.Begin();
            for (var x = from.x; x <= to.x; x++)
            {
                for (var y = from.y; y <= to.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    // The place on the map where the piece shows when the camera looks at it.
                    var place = (Vector2)cell * (layer.CellSize / parallax);
                    var isMooring = Kit.Space.IsMooring(place);
                    if (!ParallaxPiece.TryOf(layer.Look, layer.Numbers, index, cell, layer.CellSize,
                        layer.DensityAt(place, isMooring), keep, out var piece))
                    {
                        continue;
                    }

                    var plane = ParallaxMath.ToPlane(piece.Position + layer.Drift(time, piece.Phase), focus, parallax);
                    if (!frame.Window.Contains(plane, PieceReach))
                    {
                        continue;
                    }

                    var world = ParallaxMath.Behind(plane, piece.Height, layer.PushBack);
                    var view = views.Use(cell);
                    view.Show(layer.Look.ArtId, ArtVariants.Pick(piece.ArtShare, layer.Look.Variants));
                    view.SetScale(piece.Scale);
                    view.SetTint(layer.TintAt(place, isMooring));
                    view.SetPosition(world.ToPlane(), world.y);
                }
            }

            views.End();
        }

        private void DrawSpecks(in TripFrame frame, float time)
        {
            var settings = Kit.Settings.Backdrop;
            var focus = frame.Window.Focus;
            var reach = frame.Window.Reach;
            var from = Vector2Int.FloorToInt((focus - new Vector2(reach, reach)) / settings.SpeckSpacing);
            var to = Vector2Int.FloorToInt((focus + new Vector2(reach, reach)) / settings.SpeckSpacing);
            var color = Kit.Settings.Colors.Dust;
            var density = (SpeckBaseShare + Kit.Space.Mood.DustMid / FullSpeckDust) * Kit.Comfort.DustShare;
            for (var x = from.x; x <= to.x; x++)
            {
                for (var y = from.y; y <= to.y; y++)
                {
                    if (StableHash.Share(x, y, SpeckSalt + 3) >= density)
                    {
                        continue;
                    }

                    var side = StableHash.Share(x, y, SpeckSalt);
                    var depth = StableHash.Share(x, y, SpeckSalt + 1);
                    var size = StableHash.Share(x, y, SpeckSalt + 2);
                    var angle = time * SpeckRate + side * Mathf.PI * 2f;
                    var place = (new Vector2(x, y) + new Vector2(side, depth)) * settings.SpeckSpacing
                        + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle * 0.7f)) * settings.DustDrift;
                    place += PushAside(place - Kit.LocalPosition, settings.SpeckPushRadius);
                    if (frame.Window.Contains(place))
                    {
                        color.a = settings.DustAlpha * (0.5f + size);
                        Kit.Shapes.AddSquare(place.ToWorld(), Mathf.Lerp(settings.DustMinSize, settings.DustMaxSize, size), color);
                    }
                }
            }
        }

        private static Vector2 PushAside(Vector2 fromPlayer, float radius)
        {
            var distance = fromPlayer.magnitude;
            if (distance >= radius || distance < 0.01f)
            {
                return Vector2.zero;
            }

            var share = 1f - distance / radius;
            return fromPlayer / distance * (share * share * radius / 2f);
        }
    }
}

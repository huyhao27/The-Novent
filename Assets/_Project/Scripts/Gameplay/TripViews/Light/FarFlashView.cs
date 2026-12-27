using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Flashes far below: a light behind the nearer layers of the background, which stand out against it with a lit
    /// edge. Drawn after the light has decided which lamps flash.
    /// </summary>
    public sealed class FarFlashView : TripView
    {
        private const string DefaultLayer = "L4";
        private const int Sides = 40;
        private const float MiddleReach = 0.35f;
        private const float MiddleAlpha = 0.6f;
        // In front of its layer, which lies this much behind the haze.
        private const float OverHaze = 0.5f;
        private const float RimAlpha = 0.6f;
        // How much larger the outlines behind the pictures are.
        private const float RimGrowth = 1.016f;
        private static readonly Color s_rim = new Color32(196, 190, 255, 255);

        private readonly ShapeBatch _batch = new();
        private readonly ShapeBatchRenderer _renderer;
        private readonly BackdropLayer[] _layers;
        private LayerPictures _rims;

        public FarFlashView(TripViewKit kit)
            : base(kit)
        {
            _renderer = new ShapeBatchRenderer(kit.Root, kit.ShapeShader, "Far Flashes", DrawOrder.FarFlash);
            _renderer.Add();
            _layers = new BackdropLayer[kit.Settings.Backdrop.Layers.Length];
            for (var i = 0; i < _layers.Length; i++)
            {
                _layers[i] = new BackdropLayer(kit.Settings.Backdrop, kit.Layers, i);
            }
        }

        public override void Refresh(in TripFrame frame)
        {
            _batch.Clear();
            _rims?.Begin();
            if (Scene.Id == SceneIds.Belt)
            {
                var flashes = Kit.Lighting.FarFlashes;
                for (var i = 0; i < flashes.Count; i++)
                {
                    Draw(flashes[i], frame);
                }
            }

            _rims?.End();
            _renderer.Upload(_batch, frame.Window.Focus);
        }

        public override void Dispose()
        {
            _renderer.Dispose();
            _rims?.Dispose();
        }

        protected override void OnEnter()
        {
            var place = Scene.Id == SceneIds.Belt ? Kit.Paintings.Load(PaintedIds.Channels) : null;
            if (_rims == null && place != null)
            {
                _rims = new LayerPictures(Kit.Root, place.Shader, DrawOrder.FarRim, LayerPictureStyle.Light);
            }
        }

        protected override void OnLeave()
        {
            _batch.Clear();
            _renderer.Upload(_batch, Vector2.zero);
            _rims?.Clear();
        }

        private void Draw(in FarFlash flash, in TripFrame frame)
        {
            var focus = frame.Window.Focus;
            var layer = LayerOf(flash.LayerId);
            var center = ParallaxMath.OnSheet(
                focus, IsoView.ToScreen(flash.Position - focus), _layers[layer].HazeDepth(frame.Window.HalfView.y) - OverHaze);
            AddLight(center, flash.Radius, flash.Color, flash.Strength * ClarityThrough(layer));

            var fade = new Vector4(center.x, center.y, center.z, flash.Radius);
            var color = s_rim;
            color.a = RimAlpha * flash.Strength;
            foreach (var shape in Kit.DeepShapes)
            {
                // Its own layer and what lies behind it have no edge against the light.
                if (shape.Layer - PaintedLayer.L2 < layer)
                {
                    _rims?.Draw(Grown(shape, center), color, fade);
                }
            }
        }

        // Moved to the depth of the light, so the picture itself covers all but the edge.
        private static DeepShape Grown(DeepShape shape, Vector3 center)
        {
            var offset = shape.Position - center;
            shape.Position = center + (IsoView.Right * Vector3.Dot(offset, IsoView.Right) + IsoView.Up * Vector3.Dot(offset, IsoView.Up)) * RimGrowth;
            shape.Scale *= RimGrowth;
            return shape;
        }

        private int LayerOf(string layerId)
        {
            for (var i = 0; i < _layers.Length; i++)
            {
                if (_layers[i].Id == (string.IsNullOrEmpty(layerId) ? DefaultLayer : layerId))
                {
                    return i;
                }
            }

            return _layers.Length - 1;
        }

        // The haze of the nearer layers was drawn before the light and must dim it all the same.
        private float ClarityThrough(int layer)
        {
            ref readonly var mood = ref Kit.Space.Mood;
            var clarity = 1f;
            for (var i = 0; i < layer; i++)
            {
                clarity *= 1f - _layers[i].HazeOf(i == 0 ? mood.FogL2 : mood.FogL3);
            }

            return clarity;
        }

        private void AddLight(Vector3 center, float radius, Color color, float strength)
        {
            var middle = AddedLight.Screen(color, strength * MiddleAlpha);
            var first = _batch.AddPoint(center, AddedLight.Screen(color, strength));
            for (var i = 0; i < Sides; i++)
            {
                var angle = i * Mathf.PI * 2f / Sides;
                var way = (IsoView.Right * Mathf.Cos(angle) + IsoView.Up * (Mathf.Sin(angle) * IsoView.Squash)) * radius;
                _batch.AddPoint(center + way * MiddleReach, middle);
                _batch.AddPoint(center + way, Color.clear);
                var here = first + 1 + i * 2;
                var next = first + 1 + (i + 1) % Sides * 2;
                _batch.AddTriangle(first, here, next);
                _batch.AddTriangle(here, here + 1, next + 1);
                _batch.AddTriangle(here, next + 1, next);
            }
        }
    }
}

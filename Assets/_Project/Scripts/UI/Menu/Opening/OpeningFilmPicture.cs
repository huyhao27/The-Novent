using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Novent.UI.Menu.Opening
{
    internal sealed class OpeningFilmPicture : IDisposable
    {
        private const int MaxSize = 2560;
        private static readonly Color32 s_background = new(11, 4, 24, 255);
        private readonly OpeningFilmMotion _motion = new();
        private readonly IVisualCatalog _catalog;
        private readonly Dictionary<string, Sprite> _sprites = new();
        private readonly RawImage _surface;
        private readonly Material _material;
        private RenderTexture _target;

        public OpeningFilmPicture(RawImage surface, IVisualCatalog catalog)
        {
            _surface = surface;
            _surface.color = s_background;
            _catalog = catalog;
            var shader = Resources.Load<Shader>("OpeningFilm");
            if (shader == null || !shader.isSupported)
            {
                return;
            }
            _material = new Material(shader);
            var glass = new Vector4[OpeningFilmMotion.Glass.Length];
            for (var i = 0; i < glass.Length; i++)
            {
                var (x, y) = OpeningFilmMotion.Glass[i];
                glass[i] = new Vector4((float)x, (float)y);
            }
            _material.SetVectorArray("_Glass", glass);
        }

        public void Draw(int scene, double seconds, bool reduced, Vector2 viewport)
        {
            if (_material == null || viewport.x <= 0 || viewport.y <= 0)
            {
                return;
            }
            var resolution = Mathf.Min(1, MaxSize / Mathf.Max(viewport.x, viewport.y));
            var width = Mathf.Max(1, Mathf.RoundToInt(viewport.x * resolution));
            var height = Mathf.Max(1, Mathf.RoundToInt(viewport.y * resolution));
            if (_target == null || _target.width != width || _target.height != height)
            {
                ReleaseTarget();
                _target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { name = "Opening film" };
                _surface.texture = _target;
                _surface.color = Color.white;
            }
            _motion.Sample(scene, seconds, reduced);
            var camera = _motion.Camera;
            var scale = Math.Max(width / OpeningFilmMotion.Width, height / OpeningFilmMotion.Height) * camera.Zoom;
            var nx = width / (2 * scale);
            var ny = height / (2 * scale);
            var centerX = Math.Clamp(camera.X, nx, OpeningFilmMotion.Width - nx);
            var centerY = Math.Clamp(camera.Y, ny, OpeningFilmMotion.Height - ny);
            var center = new Vector2((float)centerX, (float)centerY);
            var cameraTurn = (float)camera.Turn * Mathf.Deg2Rad;

            var previous = RenderTexture.active;
            var wasSrgb = GL.sRGBWrite;
            Graphics.SetRenderTarget(_target);
            GL.sRGBWrite = _target.sRGB;
            GL.PushMatrix();
            try
            {
                GL.LoadPixelMatrix(0, width, height, 0);
                GL.Clear(false, true, ToRenderColor(s_background));
                var half = new Vector2(width * 0.5f, height * 0.5f);
                var layers = _motion.Layers;
                for (var i = 0; i < layers.Count; i++)
                {
                    DrawLayer(layers[i], center, (float)scale, cameraTurn, half);
                }
            }
            finally
            {
                GL.PopMatrix();
                Graphics.SetRenderTarget(previous);
                GL.sRGBWrite = wasSrgb;
            }
        }

        public void Dispose()
        {
            ReleaseTarget();
            if (_material != null)
            {
                Object.Destroy(_material);
            }
        }

        private void ReleaseTarget()
        {
            if (_target != null)
            {
                _surface.texture = null;
                _target.Release();
                Object.Destroy(_target);
                _target = null;
            }
        }

        private void DrawLayer(OpeningFilmMotion.Layer layer, Vector2 center, float scale, float cameraTurn, Vector2 half)
        {
            var texture = Texture2D.whiteTexture;
            var region = new Vector4(0, 0, 1, 1);
            var size = new Vector2((float)layer.Width, (float)layer.Height);
            if (layer.Art != null)
            {
                if (!_sprites.TryGetValue(layer.Art, out var sprite))
                {
                    sprite = _catalog != null && _catalog.TryGet(layer.Art, VisualStates.Default, out var entry) ? entry.Sprite : null;
                    _sprites.Add(layer.Art, sprite);
                }
                if (sprite == null)
                {
                    return;
                }

                texture = sprite.texture;
                var rect = sprite.textureRect;
                region = new Vector4(rect.x / texture.width, rect.y / texture.height,
                    rect.width / texture.width, rect.height / texture.height);
                if (!layer.IsSized)
                {
                    size = Vector2.Scale(size, sprite.rect.size);
                }
            }

            var multiply = layer.Blending == OpeningFilmMotion.Blend.Multiply;
            var additive = layer.Blending == OpeningFilmMotion.Blend.Add;
            _material.SetInt("_SrcBlend", (int)(multiply ? BlendMode.DstColor : BlendMode.SrcAlpha));
            _material.SetInt("_DstBlend", (int)(multiply ? BlendMode.Zero : additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            _material.SetFloat("_Multiply", multiply ? 1 : 0);
            _material.SetFloat("_Kind", (float)layer.Kind);
            _material.SetFloat("_ClipGlass", layer.IsGlass ? 1 : 0);
            _material.SetFloat("_Edge", (float)layer.Edge);
            _material.SetVector("_Region", region);
            var tint = new Color32((byte)(layer.Color >> 16), (byte)(layer.Color >> 8), (byte)layer.Color, 255);
            var color = ToRenderColor(tint);
            color.a = Mathf.Clamp01((float)layer.Alpha);
            _material.SetColor("_Tint", color);
            _material.mainTexture = texture;
            if (!_material.SetPass(0))
            {
                return;
            }

            var origin = new Vector2((float)layer.X, (float)layer.Y);
            var pivot = new Vector2((float)layer.PivotX, (float)layer.PivotY);
            var turn = (float)layer.Turn * Mathf.Deg2Rad;
            var sin = Mathf.Sin(turn);
            var cos = Mathf.Cos(turn);
            var sinCamera = Mathf.Sin(cameraTurn);
            var cosCamera = Mathf.Cos(cameraTurn);
            GL.Begin(GL.QUADS);
            Vertex(0, 0);
            Vertex(0, 1);
            Vertex(1, 1);
            Vertex(1, 0);
            GL.End();

            void Vertex(float u, float v)
            {
                var x = (u - pivot.x) * size.x;
                var y = (v - pivot.y) * size.y;
                var art = origin + new Vector2(x * cos - y * sin, x * sin + y * cos);
                var local = (art - center) * scale;
                var pixel = layer.IsScreen ? new Vector2(2 * half.x * u, 2 * half.y * v)
                    : half + new Vector2(local.x * cosCamera - local.y * sinCamera, local.x * sinCamera + local.y * cosCamera);
                GL.MultiTexCoord2(0, u, v);
                GL.MultiTexCoord2(1, art.x, art.y);
                GL.Vertex3(pixel.x, pixel.y, 0);
            }
        }

        private static Color ToRenderColor(Color color) => QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
    }
}

using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Novent.UI.Story
{
    /// <summary>Paints a frame of the brake scene, mixing on display values as the web does.</summary>
    internal sealed class BrakeScenePicture : IDisposable
    {
        private const string SheetId = "ILL_BrakeScene_Sheet";
        private const string BubbleId = "NPC_Tikko_Bubbles_Sheet";
        private const int SheetPixelsWide = 1095;
        private const int SheetPixelsHigh = 727;
        private const int GlowSize = 256;
        private static readonly Color32 s_background = new(11, 4, 24, 255);

        private readonly IVisualCatalog _catalog;
        private readonly Material _material;
        private readonly Dictionary<BrakeScene.Layer, Texture2D> _glows = new();
        private readonly RawImage _surface;
        private RenderTexture _target;
        private Rect _view;
        private float _scale;

        public BrakeScenePicture(RawImage surface, IVisualCatalog catalog)
        {
            _surface = surface;
            _surface.color = s_background;
            _catalog = catalog;
            // The shader of the opening film: one picture or flat colour per quad, in a blend of choice.
            var shader = Resources.Load<Shader>("OpeningFilm");
            if (shader != null && shader.isSupported)
            {
                _material = new Material(shader);
            }
        }

        public void Draw(float second, Vector2 viewport)
        {
            if (_material == null || viewport.x < 1f || viewport.y < 1f)
            {
                return;
            }
            var resolution = Mathf.Min(1f, 1920f / viewport.x);
            var width = Mathf.Max(1, Mathf.RoundToInt(viewport.x * resolution));
            var height = Mathf.Max(1, Mathf.RoundToInt(viewport.y * resolution));
            if (_target == null || _target.width != width || _target.height != height)
            {
                ReleaseTarget();
                _target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { name = "Brake scene" };
                _surface.texture = _target;
                _surface.color = Color.white;
            }
            _view = BrakeScene.View(second, (float)height / width);
            _scale = width / _view.width;

            var previous = RenderTexture.active;
            var wasSrgb = GL.sRGBWrite;
            Graphics.SetRenderTarget(_target);
            GL.sRGBWrite = false;
            GL.PushMatrix();
            try
            {
                GL.LoadPixelMatrix(0, width, height, 0);
                GL.Clear(false, true, s_background);
                foreach (var layer in BrakeScene.Layers)
                {
                    DrawLayer(layer, second);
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
            foreach (var glow in _glows.Values)
            {
                Object.Destroy(glow);
            }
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

        private void DrawLayer(BrakeScene.Layer layer, float second)
        {
            switch (layer.Kind)
            {
                case BrakeScene.Kind.Tiled:
                    var left = layer.X.At(second);
                    var first = Mathf.FloorToInt(-left / layer.Step) - 1;
                    for (var i = first; i < first + 4; i++)
                    {
                        Art(layer, new Rect(left + i * layer.Step, layer.Y.At(second), layer.Width, layer.Height),
                            layer.IsMirrored && i % 2 != 0);
                    }
                    break;
                case BrakeScene.Kind.Picture:
                    Art(layer, new Rect(layer.X.At(second), 0f, layer.Width, layer.Height), false);
                    break;
                case BrakeScene.Kind.Prop:
                    var size = layer.Scale.At(second);
                    if (size >= 0.02f)
                    {
                        var bob = layer.BobSeconds > 0f ? layer.Bob * Mathf.Sin(2f * Mathf.PI * second / layer.BobSeconds) : 0f;
                        Prop(layer.Cell, new Vector2(layer.X.At(second), layer.Y.At(second) + bob), size);
                    }
                    break;
                case BrakeScene.Kind.Lamp:
                    Prop(second >= layer.LitFrom ? layer.LitCell : layer.Cell,
                        new Vector2(layer.X.At(second), layer.Y.At(second)), 1f);
                    break;
                case BrakeScene.Kind.Glow:
                    Glow(layer, second);
                    break;
                case BrakeScene.Kind.WindowShade:
                    var window = BrakeScene.Window;
                    Quad(Rect.MinMaxRect(window.Left, window.Top, window.Right, window.Bottom), null, default, false,
                        Tint(layer.Color, layer.Alpha.At(second)), 1f);
                    break;
                case BrakeScene.Kind.RoomShade:
                    var room = Array.Find(BrakeScene.Layers, other => other.Kind == BrakeScene.Kind.Picture);
                    var sprite = Find(room.Art);
                    if (sprite != null)
                    {
                        Quad(new Rect(0f, 0f, room.Width, room.Height), sprite.texture, Region(sprite, new Rect(0f, 0f, 1f, 1f)),
                            false, Tint(layer.Color, layer.Alpha.At(second)), 7f);
                    }
                    break;
                case BrakeScene.Kind.Bubble:
                    var scale = layer.Scale.At(second);
                    var bubble = Find(BubbleId);
                    if (scale > 0.05f && bubble != null)
                    {
                        // The first of seven pictures; the tip of its tail is at (30, 127).
                        Quad(new Rect(layer.X.At(second) - 30f * scale, layer.Y.At(second) - 127f * scale, 240f * scale, 132f * scale),
                            bubble.texture, Region(bubble, new Rect(0f, 0f, 1f, 1f / 7f)), false, Color.white, 0f);
                    }
                    break;
            }
        }

        private void Art(BrakeScene.Layer layer, Rect area, bool isMirrored)
        {
            var sprite = Find(layer.Art);
            if (sprite != null)
            {
                Quad(area, sprite.texture, Region(sprite, new Rect(0f, 0f, 1f, 1f)), isMirrored, Color.white, 0f);
            }
        }

        private void Prop(BrakeScene.Cell cell, Vector2 middle, float scale)
        {
            var sprite = Find(SheetId);
            if (sprite == null)
            {
                return;
            }
            var part = cell.Area;
            var size = part.size / BrakeScene.PropSharpness * scale;
            Quad(new Rect(middle - size * 0.5f, size), sprite.texture,
                Region(sprite, new Rect(part.x / SheetPixelsWide, part.y / SheetPixelsHigh,
                    part.width / SheetPixelsWide, part.height / SheetPixelsHigh)),
                false, Color.white, 0f);
        }

        private void Glow(BrakeScene.Layer layer, float second)
        {
            var alpha = layer.Share > 0f ? BrakeScene.Lamp.At(second) * layer.Share : layer.Alpha.At(second);
            if (alpha <= 0.01f)
            {
                return;
            }
            if (!_glows.TryGetValue(layer, out var texture))
            {
                _glows.Add(layer, texture = MakeGlow(layer));
            }
            var middle = new Vector2(layer.X.At(second), layer.Y.At(second));
            Quad(new Rect(middle - Vector2.one * layer.Outer, Vector2.one * (2f * layer.Outer)), texture, new Vector4(0f, 0f, 1f, 1f),
                false, new Color(alpha, alpha, alpha, 1f), 0f, BlendMode.One, BlendMode.OneMinusSrcColor);
        }

        // Art's halo: (1 - d/outer)^2.4 x 0.75 plus a whitish core (1 - d/inner)^0.7.
        private static Texture2D MakeGlow(BrakeScene.Layer layer)
        {
            var color = (Color)Tint(layer.Color, 1f);
            var pixels = new Color32[GlowSize * GlowSize];
            for (var y = 0; y < GlowSize; y++)
            {
                for (var x = 0; x < GlowSize; x++)
                {
                    var d = new Vector2((x + 0.5f) / GlowSize * 2f - 1f, (y + 0.5f) / GlowSize * 2f - 1f).magnitude * layer.Outer;
                    var core = layer.Inner > 0f ? Mathf.Max(0f, 1f - d / layer.Inner) : 0f;
                    var value = Mathf.Pow(Mathf.Max(0f, 1f - d / layer.Outer), 2.4f) * 0.75f + Mathf.Pow(core, 0.7f);
                    var mixed = Color.Lerp(color, Color.white, core * 0.6f) * value;
                    mixed.a = 1f;
                    pixels[y * GlowSize + x] = mixed;
                }
            }
            var texture = new Texture2D(GlowSize, GlowSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private Sprite Find(string id)
        {
            return _catalog != null && _catalog.TryGet(id, VisualStates.Default, out var entry) ? entry.Sprite : null;
        }

        // A part of a picture, given as shares from its top left corner, as the shader wants it.
        private static Vector4 Region(Sprite sprite, Rect part)
        {
            var texture = sprite.texture;
            var area = sprite.textureRect;
            return new Vector4((area.x + area.width * part.x) / texture.width,
                (area.y + area.height * (1f - part.y - part.height)) / texture.height,
                area.width * part.width / texture.width, area.height * part.height / texture.height);
        }

        private static Color Tint(int color, float alpha)
        {
            Color tint = new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);
            tint.a = Mathf.Clamp01(alpha);
            return tint;
        }

        /// <param name="area">On the sheet.</param>
        /// <param name="kind">Of the shader: 0 picture, 1 flat colour, 7 the colour in the shape of the picture.</param>
        private void Quad(Rect area, Texture texture, Vector4 region, bool isMirrored, Color tint, float kind,
            BlendMode source = BlendMode.SrcAlpha, BlendMode target = BlendMode.OneMinusSrcAlpha)
        {
            if (tint.a <= 0f)
            {
                return;
            }
            _material.SetInt("_SrcBlend", (int)source);
            _material.SetInt("_DstBlend", (int)target);
            _material.SetFloat("_Multiply", 0f);
            _material.SetFloat("_ClipGlass", 0f);
            _material.SetFloat("_Kind", kind);
            _material.SetVector("_Region", region);
            _material.SetVector("_Tint", (Vector4)tint);
            _material.mainTexture = texture != null ? texture : Texture2D.whiteTexture;
            if (!_material.SetPass(0))
            {
                return;
            }
            GL.Begin(GL.QUADS);
            Vertex(0, 0);
            Vertex(0, 1);
            Vertex(1, 1);
            Vertex(1, 0);
            GL.End();

            void Vertex(float u, float v)
            {
                var pixel = (area.position + Vector2.Scale(area.size, new Vector2(u, v)) - _view.position) * _scale;
                GL.MultiTexCoord2(0, isMirrored ? 1f - u : u, v);
                GL.Vertex3(pixel.x, pixel.y, 0f);
            }
        }
    }
}

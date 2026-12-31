using System;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// The Oxygen pump painted into the airlock: a column, water at the level of the player's tank and
    /// the glass over it. Numbers are pixels of the picture, as in web 164 (tram/ve.mjs, BOM_HINH).
    /// </summary>
    public sealed class OxygenPumpView : IDisposable
    {
        private const float PixelsPerUnit = 216f;
        private const float FadeSeconds = 0.3f;
        private const int Segments = 16;
        // Towards the camera: water before the station, glass before the water.
        private const float LayerGap = 0.01f;

        // The front corner of the foot stands on this pixel.
        private static readonly Vector2 s_anchor = new(95.7f, 380.5f);
        private static readonly Vector2 s_radius = new(42.6f, 11.7f);
        private const float ColumnX = 134.4f;
        private const float EmptyY = 192.7f;
        private const float FullY = 72.7f;

        private static readonly Color s_water = new Color32(0x2E, 0x8F, 0xA8, 0xFF);
        private static readonly Color s_surface = new Color32(0x7C, 0xC9, 0xD2, 0xFF);
        private static readonly int s_texture = Shader.PropertyToID("_MainTex");
        private static readonly int s_color = Shader.PropertyToID("_Color");

        private static readonly Vector2[] s_foot = { new(3.5f, 2.1f), new(5.4f, 2.1f), new(5.4f, 2.7f), new(3.5f, 2.7f) };
        // What stood in the painting where the pump is now: hose, gas bottles and machine box.
        private static readonly Rect s_cleared = Rect.MinMaxRect(3.1f, 2f, 5.7f, 2.8f);

        private readonly GameObject _root;
        private readonly Material _solid;
        private readonly Material _clear;
        private readonly Part _station;
        private readonly Part _column;
        private readonly Part _surface;
        private readonly Part _glass;
        private readonly Vector3[] _columnCorners = new Vector3[2 * (Segments + 1)];
        private readonly Vector3[] _surfaceCorners = new Vector3[2 * Segments];
        private readonly Vector2 _from;
        private readonly Vector2 _to;
        private float _alpha;
        private float _share = -1f;

        public OxygenPumpView(Transform parent, Shader shader, Texture2D station, Texture2D glass)
        {
            PaintedQuad.WallOf(s_foot, out _from, out _to);
            _root = new GameObject("Oxygen Pump");
            _root.transform.SetParent(parent, false);
            _root.SetActive(false);
            _solid = PaintedRenderer.CreateMaterial(shader, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, true, false, DrawOrder.PaintedQueue);
            _clear = PaintedRenderer.CreateMaterial(shader, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, false, false, DrawOrder.PaintedQueue);
            var order = PaintedView.OrderOfStanding(s_foot);
            _station = new Part("Station", _root.transform, _solid, order, station, Color.white);
            _station.Mesh.vertices = PictureCorners(station, 0);
            _column = new Part("Water", _root.transform, _clear, order + 1, Texture2D.whiteTexture, s_water);
            _surface = new Part("Surface", _root.transform, _clear, order + 2, Texture2D.whiteTexture, s_surface);
            _glass = new Part("Glass", _root.transform, _clear, order + 3, glass, Color.white);
            _glass.Mesh.vertices = PictureCorners(glass, 3);
            foreach (var picture in new[] { _station.Mesh, _glass.Mesh })
            {
                picture.uv = new[] { Vector2.up, Vector2.one, Vector2.zero, Vector2.right };
                picture.triangles = new[] { 0, 1, 2, 2, 1, 3 };
                picture.RecalculateBounds();
            }

            SetLevel(1f);
            _column.Mesh.triangles = StripTriangles(Segments);
            _surface.Mesh.triangles = FanTriangles(_surfaceCorners.Length);
        }

        /// <summary>A painted piece that the pump has replaced.</summary>
        public static bool StandsInFor(PaintedPiece piece)
        {
            return piece.Layer == PaintedLayer.Standing && !piece.IsWall && Array.TrueForAll(piece.Foot, s_cleared.Contains);
        }

        /// <param name="share">0-1 of the tank.</param>
        public void Refresh(bool isShown, float share, float deltaTime)
        {
            _alpha = Mathf.MoveTowards(_alpha, isShown ? 1f : 0f, deltaTime / FadeSeconds);
            _root.SetActive(_alpha > 0f);
            if (_alpha <= 0f)
            {
                return;
            }

            SetLevel(Mathf.Clamp01(share));
            _station.Paint(_alpha);
            _column.Paint(_alpha);
            _surface.Paint(_alpha);
            _glass.Paint(_alpha);
        }

        public void Dispose()
        {
            _station.Dispose();
            _column.Dispose();
            _surface.Dispose();
            _glass.Dispose();
            Object.Destroy(_solid);
            Object.Destroy(_clear);
            Object.Destroy(_root);
        }

        private void SetLevel(float share)
        {
            if (share == _share)
            {
                return;
            }

            _share = share;
            _column.Renderer.enabled = _surface.Renderer.enabled = share > 0f;
            var level = Mathf.Lerp(EmptyY, FullY, share);
            for (var i = 0; i <= Segments; i++)
            {
                var angle = Mathf.PI * i / Segments;
                var x = ColumnX + Mathf.Cos(angle) * s_radius.x;
                var bulge = Mathf.Sin(angle) * s_radius.y;
                _columnCorners[2 * i] = Place(new Vector2(x, level), 1);
                _columnCorners[2 * i + 1] = Place(new Vector2(x, EmptyY + bulge), 1);
            }

            for (var i = 0; i < _surfaceCorners.Length; i++)
            {
                var angle = 2f * Mathf.PI * i / _surfaceCorners.Length;
                _surfaceCorners[i] = Place(new Vector2(ColumnX, level) + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * s_radius, 2);
            }

            _column.Mesh.vertices = _columnCorners;
            _column.Mesh.RecalculateBounds();
            _surface.Mesh.vertices = _surfaceCorners;
            _surface.Mesh.RecalculateBounds();
        }

        private Vector3[] PictureCorners(Texture2D picture, int layer)
        {
            // The import may shrink the texture; the pixels here are those of the drawing.
            const float Width = 382f;
            var height = Width * picture.height / picture.width;
            return new[]
            {
                Place(Vector2.zero, layer), Place(new Vector2(Width, 0f), layer),
                Place(new Vector2(0f, height), layer), Place(new Vector2(Width, height), layer)
            };
        }

        private Vector3 Place(Vector2 pixel, int layer)
        {
            var offset = (pixel - s_anchor) / PixelsPerUnit;
            var screen = IsoView.ToScreen(s_foot[0]) + new Vector2(offset.x, -offset.y);
            return IsoView.PushBack(PaintedQuad.OnWall(screen, _from, _to), -layer * LayerGap);
        }

        private static int[] StripTriangles(int segments)
        {
            var triangles = new int[segments * 6];
            for (var i = 0; i < segments; i++)
            {
                var corner = 2 * i;
                triangles[6 * i] = corner;
                triangles[6 * i + 1] = corner + 1;
                triangles[6 * i + 2] = corner + 2;
                triangles[6 * i + 3] = corner + 2;
                triangles[6 * i + 4] = corner + 1;
                triangles[6 * i + 5] = corner + 3;
            }

            return triangles;
        }

        private static int[] FanTriangles(int corners)
        {
            var triangles = new int[(corners - 2) * 3];
            for (var i = 0; i < corners - 2; i++)
            {
                triangles[3 * i + 1] = i + 1;
                triangles[3 * i + 2] = i + 2;
            }

            return triangles;
        }

        private sealed class Part
        {
            private readonly MaterialPropertyBlock _block = new();
            private Color _tint;
            private float _alpha = -1f;

            public Part(string name, Transform parent, Material material, int order, Texture texture, Color tint)
            {
                Mesh = new Mesh { name = name };
                Renderer = PaintedRenderer.Create(name, parent, Mesh);
                Renderer.sharedMaterial = material;
                Renderer.sortingOrder = order;
                _block.SetTexture(s_texture, texture);
                _tint = tint;
            }

            public Mesh Mesh { get; }

            public MeshRenderer Renderer { get; }

            public void Paint(float alpha)
            {
                if (alpha == _alpha)
                {
                    return;
                }

                _alpha = alpha;
                _tint.a = alpha;
                _block.SetColor(s_color, _tint);
                Renderer.SetPropertyBlock(_block);
            }

            public void Dispose()
            {
                Object.Destroy(Mesh);
            }
        }
    }
}

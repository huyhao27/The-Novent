using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The renderers of one painted place.</summary>
    public sealed class PaintedView : IDisposable
    {
        // Before the camera's nearest solid, behind the sheet of the light.
        private const float FrontDepth = -38f;
        private const float CoveringAlpha = 0.55f;
        // More pieces of one layer than any place has.
        private const int MostPieces = 100;

        private static readonly int s_texture = Shader.PropertyToID("_MainTex");
        private static readonly int s_color = Shader.PropertyToID("_Color");

        private readonly PaintedPlace _place;
        private readonly GameObject _root;
        private readonly Material[] _materials;
        private readonly List<Entry> _entries = new();
        private readonly List<int> _items = new();
        private readonly List<float> _distances = new();

        /// <param name="index">Among the places drawn together, keeps their pieces apart.</param>
        public PaintedView(PaintedPlace place, Transform parent, int index)
        {
            _place = place;
            _root = new GameObject(place.name);
            _root.transform.SetParent(parent, false);
            _materials = new[]
            {
                Create(BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, false, false, DrawOrder.PaintedQueue),
                Create(BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, true, false, DrawOrder.PaintedQueue),
                Create(BlendMode.One, BlendMode.One, false, true, DrawOrder.Glow.Queue),
                Create(BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, false, false, DrawOrder.Front.Queue)
            };
            for (var i = 0; i < place.Pieces.Length; i++)
            {
                var piece = place.Pieces[i];
                if (piece.IsMoving && !_items.Contains(piece.Item))
                {
                    _items.Add(piece.Item);
                    _distances.Add(0f);
                }

                _entries.Add(Build(piece, index * MostPieces + i, i));
            }
        }

        public PaintedPlace Place => _place;

        /// <summary>Asked for every piece every frame; null = all show.</summary>
        public Func<PaintedPiece, bool> Filter { get; set; }

        public Color Tint { get; set; } = Color.white;

        /// <param name="alpha">0–1 while the place comes and goes.</param>
        /// <param name="depths">Of the background layers; null for a place that has none.</param>
        /// <param name="chest">A piece in front lets the player show through.</param>
        public void Refresh(in ViewWindow window, float time, float alpha, bool hasGlow, bool isCalm, bool isSteady,
            Func<PaintedLayer, PaintedDepth> depths, Vector2 chest)
        {
            _root.SetActive(alpha > 0f);
            if (alpha <= 0f)
            {
                return;
            }

            var focus = IsoView.ToScreen(window.Focus);
            Measure(window, focus);
            foreach (var entry in _entries)
            {
                var piece = entry.Piece;
                var share = alpha;
                var isShown = (hasGlow || piece.Layer != PaintedLayer.Glow) && (Filter == null || Filter(piece));
                if (isShown && piece.IsMoving)
                {
                    var moves = !isCalm && PaintedMotion.IsAmongNearest(_distances, _items.IndexOf(piece.Item));
                    isShown = PaintedMotion.IsShown(piece, time, moves, !isSteady);
                }

                entry.Renderer.enabled = isShown;
                if (!isShown)
                {
                    continue;
                }

                if (entry.IsDeep)
                {
                    var depth = depths(piece.Layer);
                    var corner = piece.Corner + IsoView.ToScreen(window.Focus - _place.Center) * (1f - depth.Parallax) - focus;
                    entry.Renderer.transform.position = IsoView.PushBack(window.Focus.ToWorld(), piece.Layer == PaintedLayer.Front ? FrontDepth : depth.PushBack)
                        + IsoView.Right * corner.x + IsoView.Up * corner.y;
                    var inside = chest - focus - corner;
                    if (piece.Layer == PaintedLayer.Front && inside.x > 0f && inside.x < piece.Size.x && inside.y < 0f && inside.y > -piece.Size.y)
                    {
                        share *= CoveringAlpha;
                    }
                }

                entry.Paint(share, Tint);
            }
        }

        /// <summary>Floors of a higher rank cover those of a lower one: 0–2.</summary>
        public void SetRank(int rank)
        {
            foreach (var entry in _entries)
            {
                if (entry.Piece.Layer <= PaintedLayer.Floor)
                {
                    entry.Renderer.sortingOrder = entry.Order + rank * MostPieces * 2;
                }
            }
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        public void Dispose()
        {
            foreach (var entry in _entries)
            {
                Object.Destroy(entry.Mesh);
            }

            foreach (var material in _materials)
            {
                Object.Destroy(material);
            }

            Object.Destroy(_root);
        }

        // How far every moving item is from the middle of the screen.
        private void Measure(in ViewWindow window, Vector2 focus)
        {
            for (var i = 0; i < _distances.Count; i++)
            {
                _distances[i] = float.PositiveInfinity;
            }

            foreach (var entry in _entries)
            {
                var piece = entry.Piece;
                if (!piece.IsMoving || (Filter != null && !Filter(piece)))
                {
                    continue;
                }

                var offset = piece.Middle - focus;
                if (Mathf.Abs(offset.x) < window.HalfView.x + piece.Size.x / 2f && Mathf.Abs(offset.y) < window.HalfView.y + piece.Size.y / 2f)
                {
                    var item = _items.IndexOf(piece.Item);
                    _distances[item] = Mathf.Min(_distances[item], offset.magnitude);
                }
            }
        }

        private Entry Build(PaintedPiece piece, int order, int index)
        {
            var corners = new Vector3[4];
            var isDeep = piece.Layer >= PaintedLayer.Front;
            var from = Vector2.zero;
            var to = Vector2.zero;
            if (piece.Layer == PaintedLayer.Standing)
            {
                PaintedQuad.WallOf(piece.Foot, out from, out to);
            }

            for (var i = 0; i < corners.Length; i++)
            {
                var offset = new Vector2(i % 2 * piece.Size.x, -(i / 2) * piece.Size.y);
                corners[i] = isDeep ? IsoView.Right * offset.x + IsoView.Up * offset.y
                    : piece.Layer == PaintedLayer.Standing ? PaintedQuad.OnWall(piece.Corner + offset, from, to)
                    : PaintedQuad.OnFloor(piece.Corner + offset);
            }

            var mesh = new Mesh { name = "Painting" };
            mesh.vertices = corners;
            mesh.uv = new[] { Vector2.up, Vector2.one, Vector2.zero, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            mesh.RecalculateBounds();
            var renderer = PaintedRenderer.Create(piece.Texture != null ? piece.Texture.name : "Missing", _root.transform, mesh);
            renderer.sharedMaterial = _materials[MaterialOf(piece.Layer)];
            renderer.sortingOrder = OrderOf(piece, order, index);
            return new Entry(piece, renderer, mesh, isDeep);
        }

        private static int MaterialOf(PaintedLayer layer)
        {
            switch (layer)
            {
                case PaintedLayer.Outside:
                case PaintedLayer.Floor:
                    return 0;
                case PaintedLayer.Glow:
                    return 2;
                case PaintedLayer.Front:
                    return 3;
                default:
                    return 1;
            }
        }

        private static int OrderOf(PaintedPiece piece, int order, int index)
        {
            switch (piece.Layer)
            {
                case PaintedLayer.Outside:
                    return DrawOrder.Floor + index;
                case PaintedLayer.Floor:
                    // Surroundings of a neighbour must not cover the floor of a room.
                    return DrawOrder.Floor + MostPieces + index;
                case PaintedLayer.Standing:
                    return DrawOrder.Standing + FarFirst(piece.Foot);
                case PaintedLayer.Glow:
                    return DrawOrder.Glow.SortingOrder;
                case PaintedLayer.Front:
                    return DrawOrder.Front.SortingOrder;
                default:
                    return DrawOrder.Deep + (PaintedLayer.L4 - piece.Layer) * DrawOrder.DeepRange + Mathf.Min(order, DrawOrder.DeepRange - 1);
            }
        }

        // Further along the view = earlier, in steps of a fifth of a unit around the origin.
        private static int FarFirst(Vector2[] foot)
        {
            const int Steps = 990;
            var far = float.NegativeInfinity;
            foreach (var corner in foot)
            {
                far = Mathf.Max(far, Vector2.Dot(corner, IsoView.PlaneAway));
            }

            return Mathf.Clamp(Steps / 2 - Mathf.RoundToInt(far * 5f), 0, Steps);
        }

        private Material Create(BlendMode source, BlendMode target, bool writesDepth, bool isGlow, int queue)
        {
            return PaintedRenderer.CreateMaterial(_place.Shader, source, target, writesDepth, isGlow, queue);
        }

        private sealed class Entry
        {
            private readonly MaterialPropertyBlock _block = new();
            private float _alpha = -1f;
            private Color _tint;

            public Entry(PaintedPiece piece, MeshRenderer renderer, Mesh mesh, bool isDeep)
            {
                Piece = piece;
                Renderer = renderer;
                Mesh = mesh;
                IsDeep = isDeep;
                Order = renderer.sortingOrder;
                if (piece.Texture != null)
                {
                    _block.SetTexture(s_texture, piece.Texture);
                }
            }

            public PaintedPiece Piece { get; }

            public MeshRenderer Renderer { get; }

            public Mesh Mesh { get; }

            public bool IsDeep { get; }

            public int Order { get; }

            public void Paint(float alpha, Color tint)
            {
                if (alpha == _alpha && tint == _tint)
                {
                    return;
                }

                _alpha = alpha;
                _tint = tint;
                tint.a = alpha;
                _block.SetColor(s_color, tint);
                Renderer.SetPropertyBlock(_block);
            }
        }
    }
}

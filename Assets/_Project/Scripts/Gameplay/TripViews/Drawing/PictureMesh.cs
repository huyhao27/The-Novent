using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Quads and pie slices of one picture facing the camera, built anew every time. A share is a turn
    /// clockwise from the top, 0 to 1.
    /// </summary>
    public sealed class PictureMesh : IDisposable
    {
        private static readonly int s_texture = Shader.PropertyToID("_MainTex");
        private static readonly int s_color = Shader.PropertyToID("_Color");
        private static readonly int s_mask = Shader.PropertyToID("_MaskTex");
        private static readonly int s_maskRect = Shader.PropertyToID("_MaskRect");
        private static readonly int s_depthTest = Shader.PropertyToID("_DepthTest");

        private readonly List<Vector3> _corners = new();
        private readonly List<Vector2> _uvs = new();
        private readonly List<Vector2> _maskUvs = new();
        private readonly List<int> _triangles = new();
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly MeshRenderer _renderer;

        /// <param name="isOverAll">Seen through everything, like an interface mark.</param>
        public PictureMesh(string name, Transform parent, int order, bool isOverAll)
        {
            _mesh = new Mesh { name = name };
            _mesh.MarkDynamic();
            _material = new Material(PictureShader.Get());
            _material.SetFloat(s_depthTest, (float)(isOverAll ? CompareFunction.Always : CompareFunction.LessEqual));
            _renderer = PaintedRenderer.Create(name, parent, _mesh);
            _renderer.sharedMaterial = _material;
            _renderer.sortingOrder = order;
            _renderer.enabled = false;
        }

        /// <summary>Starts over; nothing shows until Show.</summary>
        public void Clear()
        {
            _corners.Clear();
            _uvs.Clear();
            _maskUvs.Clear();
            _triangles.Clear();
            _renderer.enabled = false;
        }

        /// <param name="right">From the middle to the right edge of the picture.</param>
        /// <param name="up">From the middle to the top edge.</param>
        public void AddQuad(Vector3 center, Vector3 right, Vector3 up)
        {
            var first = _corners.Count;
            for (var i = 0; i < 4; i++)
            {
                Add(center, right, up, new Vector2(i % 2 * 2 - 1, i / 2 * 2 - 1));
            }
            _triangles.AddRange(new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3 });
        }

        /// <summary>The part of the picture between two shares of a turn round its middle.</summary>
        public void AddWedge(Vector3 center, Vector3 right, Vector3 up, float from, float to)
        {
            if (to - from <= 0f)
            {
                return;
            }
            var middle = _corners.Count;
            Add(center, right, up, Vector2.zero);
            Add(center, right, up, OnEdge(from));
            // The corners of the picture lie at the eighths of a turn.
            for (var corner = Mathf.Floor(from * 4f - 0.5f) + 1f; (corner + 0.5f) / 4f < to; corner++)
            {
                Add(center, right, up, OnEdge((corner + 0.5f) / 4f));
            }
            Add(center, right, up, OnEdge(to));
            for (var i = middle + 2; i < _corners.Count; i++)
            {
                _triangles.AddRange(new[] { middle, i - 1, i });
            }
        }

        /// <summary>Where the edge of a square is at a share of a turn, in -1..1.</summary>
        public static Vector2 OnEdge(float share)
        {
            var angle = share * 2f * Mathf.PI;
            var way = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            return way / Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y));
        }

        /// <summary>Sets where each corner lies on the mask picture, in its texture.</summary>
        public void Mask(Sprite mask, Func<Vector3, Vector2> pixelOf)
        {
            var area = mask.rect;
            var texture = mask.texture;
            for (var i = 0; i < _corners.Count; i++)
            {
                var pixel = area.position + pixelOf(_corners[i]);
                _maskUvs[i] = new Vector2(pixel.x / texture.width, pixel.y / texture.height);
            }
            _material.SetTexture(s_mask, texture);
            _material.SetVector(s_maskRect, new Vector4(area.xMin / texture.width, area.yMin / texture.height,
                area.xMax / texture.width, area.yMax / texture.height));
        }

        public void Show(Sprite sprite, float alpha)
        {
            var texture = sprite.texture;
            var area = sprite.textureRect;
            for (var i = 0; i < _uvs.Count; i++)
            {
                var share = _uvs[i];
                _uvs[i] = new Vector2((area.x + area.width * share.x) / texture.width, (area.y + area.height * share.y) / texture.height);
            }
            _mesh.Clear();
            _mesh.SetVertices(_corners);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetUVs(1, _maskUvs);
            _mesh.SetTriangles(_triangles, 0);
            _material.SetTexture(s_texture, texture);
            _material.SetColor(s_color, new Color(1f, 1f, 1f, alpha));
            _renderer.enabled = alpha > 0f;
        }

        public void Dispose()
        {
            Object.Destroy(_mesh);
            Object.Destroy(_material);
            Object.Destroy(_renderer.gameObject);
        }

        private void Add(Vector3 center, Vector3 right, Vector3 up, Vector2 at)
        {
            _corners.Add(center + right * at.x + up * at.y);
            _uvs.Add((at + Vector2.one) * 0.5f);
            _maskUvs.Add(Vector2.zero);
        }
    }
}

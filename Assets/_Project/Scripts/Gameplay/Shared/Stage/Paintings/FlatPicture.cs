using System;
using Novent.Gameplay.Shared.Cameras;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// One picture placed the way web 164 places it: a rectangle of the screen around a plane point. It lies
    /// on the floor, so that walls in front hide it, or stands upright through the point.
    /// </summary>
    public sealed class FlatPicture : IDisposable
    {
        // Clear of the painted floor under it.
        private const float OverFloor = 0.1f;

        private static readonly int s_texture = Shader.PropertyToID("_MainTex");
        private static readonly int s_color = Shader.PropertyToID("_Color");
        private static readonly int[] s_triangles = { 0, 1, 2, 2, 1, 3 };

        private readonly bool _isUpright;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly MeshRenderer _renderer;
        private readonly Vector3[] _corners = new Vector3[4];
        private readonly Vector2[] _uvs = new Vector2[4];

        /// <param name="isAdded">Light added over what is behind, not paint over it.</param>
        public FlatPicture(string name, Transform parent, Shader shader, bool isAdded, int order, bool isUpright = false)
        {
            _isUpright = isUpright;
            _mesh = new Mesh { name = name };
            _mesh.MarkDynamic();
            _material = PaintedRenderer.CreateMaterial(shader, isAdded ? BlendMode.One : BlendMode.SrcAlpha,
                isAdded ? BlendMode.One : BlendMode.OneMinusSrcAlpha, false, isAdded, DrawOrder.PaintedQueue);
            _renderer = PaintedRenderer.Create(name, parent, _mesh);
            _renderer.sharedMaterial = _material;
            _renderer.sortingOrder = order;
            _renderer.enabled = false;
        }

        /// <summary>The floor point that shows this far (u on screen, right and up) from the anchor.</summary>
        public static Vector2 OnFloor(Vector2 anchor, Vector2 screen)
        {
            return anchor + IsoView.PlaneRight * screen.x + IsoView.PlaneAway * (screen.y / IsoView.Squash);
        }

        /// <param name="screen">u on screen around the anchor, y up.</param>
        /// <param name="cell">The part of the picture to show, 0–1.</param>
        public void Show(Sprite sprite, Vector2 anchor, Rect screen, Rect cell, float alpha = 1f,
            float radians = 0f, float pivotY = 0f)
        {
            _renderer.enabled = sprite != null && alpha > 0f;
            if (!_renderer.enabled)
            {
                return;
            }
            var texture = sprite.texture;
            var area = sprite.textureRect;
            var cos = Mathf.Cos(radians);
            var sin = Mathf.Sin(radians);
            for (var i = 0; i < 4; i++)
            {
                var share = new Vector2(i % 2, i / 2);
                var at = screen.position + Vector2.Scale(screen.size, share);
                if (radians != 0f)
                {
                    var y = at.y - pivotY;
                    at = new Vector2(at.x * cos - y * sin, pivotY + at.x * sin + y * cos);
                }
                _corners[i] = _isUpright
                    ? new Vector3(anchor.x, 0f, anchor.y) + IsoView.Right * at.x + IsoView.Up * at.y
                    : new Vector3(OnFloor(anchor, at).x, 0f, OnFloor(anchor, at).y);
                _corners[i] -= IsoView.Forward * OverFloor;
                var part = cell.position + Vector2.Scale(cell.size, share);
                _uvs[i] = new Vector2((area.x + area.width * part.x) / texture.width, (area.y + area.height * part.y) / texture.height);
            }
            Apply(texture, alpha);
        }

        public void Show(Sprite sprite, Vector2 anchor, Rect screen, float alpha = 1f)
        {
            Show(sprite, anchor, screen, new Rect(0f, 0f, 1f, 1f), alpha);
        }

        /// <summary>The rectangle of art cut around a point of it, as web 164 writes it: px from the top left.</summary>
        public static Rect Around(float anchorX, float anchorY, float width, float height, float pixelsPerUnit)
        {
            return new Rect(-anchorX / pixelsPerUnit, (anchorY - height) / pixelsPerUnit, width / pixelsPerUnit, height / pixelsPerUnit);
        }

        /// <summary>The cell of one frame in a sheet of 4 columns and 3 rows, read from the top left.</summary>
        public static Rect DoorFrame(int frame)
        {
            return new Rect(frame % 4 / 4f, 1f - (frame / 4 + 1) / 3f, 1f / 4f, 1f / 3f);
        }

        /// <summary>Lies on the floor with its right edge toward a plane direction, at its own size.</summary>
        public void ShowAlong(Sprite sprite, Vector2 center, Vector2 heading, float pixelsPerUnit, float alpha = 1f)
        {
            _renderer.enabled = sprite != null && alpha > 0f;
            if (!_renderer.enabled)
            {
                return;
            }
            var area = sprite.textureRect;
            var along = heading * (area.width / pixelsPerUnit / 2f);
            var across = new Vector2(-heading.y, heading.x) * (area.height / pixelsPerUnit / 2f);
            for (var i = 0; i < 4; i++)
            {
                var share = new Vector2(i % 2, i / 2);
                var at = center + along * (share.x * 2f - 1f) + across * (share.y * 2f - 1f);
                _corners[i] = new Vector3(at.x, 0f, at.y) - IsoView.Forward * OverFloor;
                _uvs[i] = new Vector2((area.x + area.width * share.x) / sprite.texture.width,
                    (area.y + area.height * share.y) / sprite.texture.height);
            }
            Apply(sprite.texture, alpha);
        }

        public void Hide()
        {
            _renderer.enabled = false;
        }

        private void Apply(Texture texture, float alpha)
        {
            _mesh.vertices = _corners;
            _mesh.uv = _uvs;
            _mesh.triangles = s_triangles;
            _mesh.RecalculateBounds();
            _material.SetTexture(s_texture, texture);
            _material.SetColor(s_color, new Color(1f, 1f, 1f, alpha));
        }

        public void Dispose()
        {
            Object.Destroy(_mesh);
            Object.Destroy(_material);
            Object.Destroy(_renderer.gameObject);
        }
    }
}

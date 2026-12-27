using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Pictures of the background that blend, turn around their middle and change every frame. Draw them between
    /// Begin and End; the renderers are reused.
    /// </summary>
    public sealed class LayerPictures : IDisposable
    {
        // Turns a sprite's mesh towards the camera.
        private static readonly Quaternion s_facing = Quaternion.LookRotation(IsoView.Forward, IsoView.Up);

        private static readonly int s_texture = Shader.PropertyToID("_MainTex");
        private static readonly int s_color = Shader.PropertyToID("_Color");
        private static readonly int s_isFlat = Shader.PropertyToID("_IsFlat");
        private static readonly int s_fadeCircle = Shader.PropertyToID("_FadeCircle");

        private readonly Transform _root;
        private readonly Material _material;
        private readonly int _order;
        private readonly bool _isStacked;
        private readonly List<Slot> _slots = new();
        private readonly Dictionary<Sprite, Mesh> _meshes = new();
        private int _used;

        /// <param name="shader">Novent/Painting.</param>
        /// <param name="isStacked">Every picture gets the next sorting order, so later ones cover earlier ones.</param>
        public LayerPictures(Transform root, Shader shader, DrawSlot slot, LayerPictureStyle style, bool isStacked = false)
        {
            _root = root;
            _order = slot.SortingOrder;
            _isStacked = isStacked;
            var isLight = style == LayerPictureStyle.Light;
            _material = PaintedRenderer.CreateMaterial(shader, isLight ? BlendMode.One : BlendMode.SrcAlpha,
                isLight ? BlendMode.One : BlendMode.OneMinusSrcAlpha, style == LayerPictureStyle.Picture, isLight, slot.Queue);
            _material.SetFloat(s_isFlat, style == LayerPictureStyle.Picture ? 0f : 1f);
        }

        public void Begin()
        {
            _used = 0;
        }

        /// <param name="tilt">Degrees counter-clockwise on screen.</param>
        public DeepShape ShapeOf(Sprite sprite, Vector3 middle, float tilt, Vector2 scale)
        {
            return new DeepShape
            {
                Mesh = MeshOf(sprite), Texture = sprite.texture, Position = middle,
                Rotation = s_facing * Quaternion.Euler(0f, 0f, tilt), Scale = new Vector3(scale.x, scale.y, 1f)
            };
        }

        /// <param name="fade">Place and radius beyond which nothing shows; zero = everywhere.</param>
        public void Draw(in DeepShape shape, Color color, Vector4 fade = default)
        {
            if (_used == _slots.Count)
            {
                _slots.Add(new Slot(PaintedRenderer.Create("Layer Picture", _root, null)));
                _slots[_used].Renderer.sharedMaterial = _material;
                _slots[_used].Renderer.sortingOrder = _order + (_isStacked ? _used : 0);
            }

            var slot = _slots[_used++];
            slot.Filter.sharedMesh = shape.Mesh;
            slot.Block.SetTexture(s_texture, shape.Texture);
            slot.Block.SetColor(s_color, color);
            slot.Block.SetVector(s_fadeCircle, fade);
            slot.Renderer.SetPropertyBlock(slot.Block);
            slot.Renderer.transform.SetPositionAndRotation(shape.Position, shape.Rotation);
            slot.Renderer.transform.localScale = shape.Scale;
            slot.Renderer.enabled = true;
        }

        public void End()
        {
            for (var i = _used; i < _slots.Count; i++)
            {
                _slots[i].Renderer.enabled = false;
            }
        }

        public void Clear()
        {
            Begin();
            End();
        }

        // The renderers go down with the root.
        public void Dispose()
        {
            Object.Destroy(_material);
            foreach (var pair in _meshes)
            {
                Object.Destroy(pair.Value);
            }
        }

        // Moved so that it turns around its middle.
        private Mesh MeshOf(Sprite sprite)
        {
            if (_meshes.TryGetValue(sprite, out var mesh))
            {
                return mesh;
            }

            var corners = sprite.vertices;
            var vertices = new Vector3[corners.Length];
            for (var i = 0; i < corners.Length; i++)
            {
                vertices[i] = (Vector3)corners[i] - sprite.bounds.center;
            }

            mesh = new Mesh { name = sprite.name, vertices = vertices, uv = sprite.uv };
            mesh.SetTriangles(sprite.triangles, 0);
            mesh.RecalculateBounds();
            _meshes[sprite] = mesh;
            return mesh;
        }

        private sealed class Slot
        {
            public readonly MeshRenderer Renderer;
            public readonly MeshFilter Filter;
            public readonly MaterialPropertyBlock Block = new();

            public Slot(MeshRenderer renderer)
            {
                Renderer = renderer;
                Filter = renderer.GetComponent<MeshFilter>();
            }
        }
    }
}

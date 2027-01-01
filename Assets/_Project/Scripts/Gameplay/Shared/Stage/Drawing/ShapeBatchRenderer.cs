using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Puts a ShapeBatch on screen.</summary>
    public sealed class ShapeBatchRenderer : IDisposable
    {
        private static readonly int s_sourceBlend = Shader.PropertyToID("_SourceBlend");
        private static readonly int s_targetBlend = Shader.PropertyToID("_TargetBlend");

        // Never culled: the batch always holds what is around the camera.
        private static readonly Vector3 s_size = new Vector3(1000f, 1000f, 1000f);

        private readonly GameObject _object;
        private readonly Mesh _mesh;
        private readonly Material _material;

        /// <param name="slot">When it is drawn among everything else, see DrawOrder.</param>
        public ShapeBatchRenderer(Transform root, Shader shader, string name, DrawSlot slot)
        {
            _object = new GameObject(name);
            _object.transform.SetParent(root, false);
            _mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            _mesh.MarkDynamic();
            _material = new Material(shader) { renderQueue = slot.Queue };
            _object.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _object.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = slot.SortingOrder;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Multiplies the picture below by twice the vertex colour instead of covering it.</summary>
        public void Multiply()
        {
            _material.SetFloat(s_sourceBlend, (float)BlendMode.DstColor);
            _material.SetFloat(s_targetBlend, (float)BlendMode.SrcColor);
            // The web keeps the boss out of the room's light; its shader marks the stencil for that.
            _material.SetFloat("_StencilComp", (float)CompareFunction.NotEqual);
        }

        /// <summary>Adds its colour to the picture below: light in the air.</summary>
        public void Add()
        {
            _material.SetFloat(s_sourceBlend, (float)BlendMode.SrcAlpha);
            _material.SetFloat(s_targetBlend, (float)BlendMode.One);
        }

        public void Upload(ShapeBatch batch, Vector2 focus)
        {
            _mesh.Clear();
            if (batch.Vertices.Count == 0)
            {
                return;
            }
            _mesh.SetVertices(batch.Vertices);
            _mesh.SetColors(batch.Colors);
            _mesh.SetTriangles(batch.Triangles, 0, false);
            _mesh.bounds = new Bounds(new Vector3(focus.x, 0f, focus.y), s_size);
        }

        public void Dispose()
        {
            Object.Destroy(_object);
            Object.Destroy(_mesh);
            Object.Destroy(_material);
        }
    }
}

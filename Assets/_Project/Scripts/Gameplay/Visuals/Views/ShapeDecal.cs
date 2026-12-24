using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>A flat warning shape. The mesh is rebuilt only when its shape changes, so moving it is free.</summary>
    public sealed class ShapeDecal : MonoBehaviour, IShapeDecal
    {
        private const float Height = 0.01f;
        private const int Segments = 48;

        private readonly MeshData _data = new();
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private (int Shape, float A, float B, Color32 Color) _built;

        public void Bind(VisualAssets assets)
        {
            _renderer = VisualAssets.CreateRenderer("Shape", transform, out var filter);
            _mesh = new Mesh { name = "Decal" };
            _mesh.MarkDynamic();
            filter.sharedMesh = _mesh;
            _renderer.sharedMaterial = assets.Decal;
            _renderer.enabled = false;
        }

        public void ShowDisc(Vector2 center, float radius, Color color)
        {
            if (Changed(1, radius, 0f, color))
            {
                ShapeMeshMath.AddSector(_data, 0f, radius, 360f, Segments, color);
                _data.CopyTo(_mesh);
            }
            Place(center, Vector2.up);
        }

        public void ShowRing(Vector2 center, float radius, float width, Color color)
        {
            if (Changed(2, radius, width, color))
            {
                ShapeMeshMath.AddSector(_data, radius - width, radius, 360f, Segments, color);
                _data.CopyTo(_mesh);
            }
            Place(center, Vector2.up);
        }

        public void ShowStrip(Vector2 from, Vector2 to, float width, Color color)
        {
            var along = to - from;
            var length = along.magnitude;
            if (Changed(3, length, width, color))
            {
                ShapeMeshMath.AddStrip(_data, length, width, color);
                _data.CopyTo(_mesh);
            }
            Place(from, along);
        }

        public void ShowCone(Vector2 origin, Vector2 direction, float radius, float angleDegrees, Color color)
        {
            if (Changed(4, radius, angleDegrees, color))
            {
                ShapeMeshMath.AddSector(_data, 0f, radius, angleDegrees, Segments, color);
                _data.CopyTo(_mesh);
            }
            Place(origin, direction);
        }

        public void Hide()
        {
            _renderer.enabled = false;
        }

        public void Release()
        {
            VisualAssets.Destroy(gameObject);
        }

        private void OnDestroy()
        {
            VisualAssets.Destroy(_mesh);
        }

        private bool Changed(int shape, float a, float b, Color32 color)
        {
            var next = (shape, a, b, color);
            if (_built.Shape == shape && _built.A == a && _built.B == b && _built.Color.r == color.r
                && _built.Color.g == color.g && _built.Color.b == color.b && _built.Color.a == color.a)
            {
                return false;
            }
            _built = next;
            _data.Clear();
            return true;
        }

        private void Place(Vector2 origin, Vector2 forward)
        {
            var direction = forward.sqrMagnitude > 0f ? new Vector3(forward.x, 0f, forward.y) : Vector3.forward;
            transform.SetPositionAndRotation(new Vector3(origin.x, Height, origin.y), Quaternion.LookRotation(direction));
            _renderer.enabled = true;
        }
    }
}

using System;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.StationViews
{
    internal sealed class RoomRelight : IDisposable
    {
        private const int MaxCorners = 16;
        private const int DustCount = 9;
        private const float WallLightHeight = 1.8f;
        private static readonly int s_corners = Shader.PropertyToID("_RoomCorners");
        private static readonly int s_count = Shader.PropertyToID("_RoomCount");
        private static readonly int s_light = Shader.PropertyToID("_RoomLight");
        private static readonly Color s_dust = new Color32(255, 236, 200, 242);

        private readonly Vector4[] _corners = new Vector4[MaxCorners];
        private readonly Vector3[] _vertices = new Vector3[4];
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly MeshRenderer _renderer;

        private Vector2[] _rim;
        private Vector2 _center;
        private Vector2 _door;
        private Vector2 _axis;
        private float _length;
        private float _started;

        public RoomRelight(Transform root)
        {
            var shader = Resources.Load<Shader>("RoomRelight");
            if (shader == null || !shader.isSupported)
            {
                return;
            }

            var item = new GameObject("Room relight");
            item.transform.SetParent(root, false);
            _mesh = new Mesh { name = "Room relight", vertices = _vertices, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            _material = new Material(shader) { renderQueue = DrawOrder.Glow.Queue + 1 };
            item.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = item.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.sortingOrder = DrawOrder.Glow.SortingOrder;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }

        public void Start(Vector2[] rim, Vector2 hub, float time)
        {
            if (_renderer == null || rim.Length < 3 || rim.Length > MaxCorners)
            {
                return;
            }

            _rim = rim;
            _started = time;
            _center = RepairWave.Center(rim);
            _door = RepairWave.Door(rim, hub);
            _axis = (_center - _door).normalized;
            _length = 0f;
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = -min;
            for (var i = 0; i < rim.Length; i++)
            {
                var corner = Vector2.Lerp(_center, rim[i], 0.95f);
                _corners[i] = new Vector4(corner.x, corner.y, 0f, 0f);
                _length = Mathf.Max(_length, Vector2.Dot(rim[i] - _door, _axis));
                var screen = IsoView.ToScreen(corner);
                min = Vector2.Min(min, screen);
                max = Vector2.Max(max, screen);
            }

            // A screen plane covers the union of the three floor outlines raised to the web's wall heights.
            max.y += WallLightHeight * IsoView.Squash;
            _vertices[0] = At(min.x, min.y);
            _vertices[1] = At(min.x, max.y);
            _vertices[2] = At(max.x, max.y);
            _vertices[3] = At(max.x, min.y);
            _mesh.vertices = _vertices;
            _material.SetInteger(s_count, rim.Length);
            _material.SetVectorArray(s_corners, _corners);
        }

        public void Draw(ShapeBatch glow, float time, bool isCalm, bool isSteady)
        {
            if (_renderer == null)
            {
                return;
            }

            var elapsed = time - _started;
            _renderer.enabled = _rim != null && _length > 0f && elapsed >= 0f && elapsed < RepairWave.Duration;
            if (!_renderer.enabled)
            {
                return;
            }

            var sweep = Mathf.Clamp01(elapsed / RepairWave.Sweep);
            var depth = isCalm ? 0.5f : sweep * (2f - sweep);
            var radius = Mathf.Min(4.2f, _length * (isCalm ? 0.95f : 0.5f + 0.35f * sweep));
            var strength = isCalm ? 0.55f * Mathf.Sin(Mathf.PI * elapsed / RepairWave.Duration)
                : 0.8f * Mathf.Min(1f, elapsed / 0.12f) * Mathf.Min(1f, (RepairWave.Duration - elapsed) / 0.6f);
            var center = _door + _axis * (_length * depth);
            _material.SetVector(s_light, new Vector4(center.x, center.y, radius, strength));
            if (!isSteady && !isCalm)
            {
                DrawDust(glow, elapsed);
            }
        }

        private void DrawDust(ShapeBatch glow, float elapsed)
        {
            for (var i = 0; i < DustCount; i++)
            {
                var corner = Mathf.FloorToInt(Mathf.Repeat(i * 0.618f + 0.2f, 1f) * _rim.Length);
                var share = Mathf.Repeat(i * 0.755f + 0.4f, 1f);
                var seed = Mathf.Repeat(i * 0.37f + 0.1f, 1f);
                var point = Vector2.Lerp(_center, _rim[corner], 0.2f + 0.6f * share);
                var arrival = RepairWave.Arrival(Vector2.Dot(point - _door, _axis) / _length);
                var age = (elapsed - arrival) / (0.35f + 0.2f * seed);
                if (age <= 0f || age >= 1f)
                {
                    continue;
                }

                var center = IsoView.PushBack(point.ToWorld(0.3f + 0.7f * seed + 0.25f * age), ShapeBatch.OnTop);
                var radius = (9f + 9f * seed) / 108f * Mathf.Sin(Mathf.PI * Mathf.Pow(age, 0.6f));
                var first = glow.AddPoint(center, s_dust);
                for (var j = 0; j < 8; j++)
                {
                    var angle = j * Mathf.PI / 4f;
                    var arm = (j % 2 == 0 ? 1f : 0.2f) * radius;
                    glow.AddPoint(center + (IsoView.Right * Mathf.Cos(angle) + IsoView.Up * Mathf.Sin(angle)) * arm, s_dust);
                    glow.AddTriangle(first, first + 1 + j, first + 1 + (j + 1) % 8);
                }
            }
        }

        private static Vector3 At(float x, float y)
        {
            return IsoView.Right * x + IsoView.Up * y + IsoView.Forward * -35f;
        }

        public void Dispose()
        {
            if (_renderer != null)
            {
                Object.Destroy(_renderer.gameObject);
                Object.Destroy(_mesh);
                Object.Destroy(_material);
            }
        }
    }
}

using System;
using Novent.Gameplay.Shared.Creatures;
using UnityEngine;
using UnityEngine.Rendering;

namespace Novent.Gameplay.Visuals.Creatures
{
    internal sealed class DriftlifePicture : IDisposable
    {
        private const float MinimumSliceWidth = 24f;
        private const float MinimumOverlap = 16f;
        private const float MinimumJointWidth = 0.05f;
        private const float AttackTint = 0.75f;

        private static readonly int s_texture = Shader.PropertyToID("_MainTex");
        private static readonly int s_projection = Shader.PropertyToID("_RigProjection");
        private static readonly Color32 s_white = new(255, 255, 255, 255);

        private readonly DriftlifeRig _rig;
        private readonly DriftlifePose _pose;
        private readonly Material _compositor;
        private readonly MaterialPropertyBlock _body;
        private readonly MaterialPropertyBlock _outline;
        private readonly CommandBuffer _commands = new() { name = "Compose Driftlife" };
        private readonly MeshData _bodyData = new();
        private readonly MeshData _outlineData = new();
        private readonly Mesh _bodyMesh = new();
        private readonly Mesh _outlineMesh = new();
        private readonly Matrix4x4[] _joints;
        private readonly bool[] _isJointReady;
        private readonly Slice[] _slices;
        private readonly Color32[][] _poseColors;
        private readonly Bounds _canvasBounds;

        public DriftlifePicture(DriftlifeRig rig, Texture2D body, Texture2D outline, Material compositor)
        {
            _rig = rig;
            _pose = new DriftlifePose(rig);
            _compositor = compositor;
            var data = rig.Definition;
            _joints = new Matrix4x4[data.parts.Length];
            _isJointReady = new bool[data.parts.Length];
            _poseColors = BuildColors(data);

            var maxSlices = 0;
            var bodyQuads = 0;
            var outlineQuads = 0;
            foreach (var part in data.parts)
            {
                if (part.IsStrip)
                {
                    var count = 1 + Mathf.CeilToInt((part.area[2] - StripRoot(part)) / SliceWidth(part));
                    maxSlices = Mathf.Max(maxSlices, count);
                    bodyQuads += count;
                }
                else
                {
                    bodyQuads++;
                    outlineQuads++;
                }
            }
            _slices = new Slice[maxSlices];
            Reserve(_bodyData, bodyQuads);
            Reserve(_outlineData, outlineQuads);
            _bodyMesh.MarkDynamic();
            _outlineMesh.MarkDynamic();

            var padX = data.padding[0];
            var padY = data.padding[1];
            var width = data.size[0] + 2 * padX;
            var height = data.size[1] + 2 * padY;
            var projection = GL.GetGPUProjectionMatrix(
                Matrix4x4.Ortho(-padX, data.size[0] + padX, data.size[1] + padY, -padY, -1f, 1f), true);

            _body = Properties(body, projection);
            if (outline != null)
            {
                _outline = Properties(outline, projection);
            }

            // Web 164 composes at the density of the old rest sprite, with room for the moving parts.
            Texture = new RenderTexture((width + 1) / 2, (height + 1) / 2, 0, RenderTextureFormat.ARGB32)
            {
                name = "Driftlife composite",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Size = new Vector2(width, height);
            Pivot = new Vector2(padX + data.anchor[0], height - padY - data.anchor[1]);
            PixelsPerUnit = data.pixelsPerUnit;
            _canvasBounds = new Bounds(new Vector3(data.size[0] * 0.5f, data.size[1] * 0.5f, 0f),
                new Vector3(width, height, 1f));
            Normal = BuildBillboard(false);
            Flipped = BuildBillboard(true);
            // Covers the texture corners even after tilt or flip.
            Radius = Vector2.Max(Pivot, Size - Pivot).magnitude / PixelsPerUnit;
        }

        public RenderTexture Texture { get; }
        public Vector2 Size { get; }
        public Vector2 Pivot { get; }
        public float PixelsPerUnit { get; }
        public float Radius { get; }
        public Mesh Normal { get; }
        public Mesh Flipped { get; }

        public void Reset()
        {
            _pose.Reset();
        }

        public bool Draw(CreatureMood mood, float time, float sinceHit, float offset, bool isReduced)
        {
            if (!Texture.IsCreated() && !Texture.Create())
            {
                return false;
            }

            _pose.Advance(mood, time, sinceHit, offset, isReduced);
            Array.Clear(_isJointReady, 0, _isJointReady.Length);
            _bodyData.Clear();
            _outlineData.Clear();
            var parts = _rig.Definition.parts;
            var colors = _poseColors[_pose.PoseIndex];
            for (var i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                if (part.IsStrip)
                {
                    AddStrip(i, part);
                }
                else
                {
                    var area = part.area;
                    // Keep the topology fixed even when a nearly closed wing should draw nothing.
                    var transform = Mathf.Abs(_pose.Read(i, 1)) >= MinimumJointWidth
                        ? Joint(i)
                        : Matrix4x4.Scale(Vector3.zero);
                    var origin = new Vector2(part.origin[0], part.origin[1]);
                    AddQuad(_bodyData, transform, origin, area[2], area[3], area[0], area[1], colors[i]);
                    // GD-162 leaves strip outlines to the silhouette of the full composite.
                    if (_outline != null)
                    {
                        AddQuad(_outlineData, transform, origin, area[2], area[3], area[0], area[1], s_white);
                    }
                }
            }

            _commands.Clear();
            _commands.SetRenderTarget(Texture);
            _commands.ClearRenderTarget(false, true, Color.clear);
            if (_outlineData.Vertices.Count > 0)
            {
                Upload(_outlineData, _outlineMesh);
                _commands.DrawMesh(_outlineMesh, Matrix4x4.identity, _compositor, 0, 0, _outline);
            }
            if (_bodyData.Vertices.Count > 0)
            {
                Upload(_bodyData, _bodyMesh);
                _commands.DrawMesh(_bodyMesh, Matrix4x4.identity, _compositor, 0, 0, _body);
            }
            var previous = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(_commands);
            RenderTexture.active = previous;
            return true;
        }

        public void Dispose()
        {
            _commands.Release();
            VisualAssets.Destroy(_bodyMesh);
            VisualAssets.Destroy(_outlineMesh);
            VisualAssets.Destroy(Normal);
            VisualAssets.Destroy(Flipped);
            Texture.Release();
            VisualAssets.Destroy(Texture);
        }

        private Matrix4x4 Joint(int index)
        {
            if (_isJointReady[index])
            {
                return _joints[index];
            }

            var part = _rig.Definition.parts[index];
            var pivot = new Vector3(part.pivot[0], part.pivot[1], 0f);
            var shift = new Vector3(_pose.Read(index, 2), _pose.Read(index, 3), 0f);
            var turn = Rotation(_pose.Read(index, 0) + part.axis);
            var scale = Matrix4x4.Scale(new Vector3(_pose.Read(index, 1), 1f, 1f));
            var parent = part.parent < 0 ? Matrix4x4.identity : Joint(part.parent);
            var matrix = parent * Matrix4x4.Translate(pivot + shift) * turn * scale *
                Rotation(-part.axis) * Matrix4x4.Translate(-pivot);
            _joints[index] = matrix;
            _isJointReady[index] = true;
            return matrix;
        }

        private Mesh BuildBillboard(bool isFlipped)
        {
            var data = new MeshData();
            BillboardMeshMath.Build(data, Size, Pivot, PixelsPerUnit, new Rect(0f, 0f, 1f, 1f), false, isFlipped);
            var mesh = new Mesh { name = "Driftlife billboard" };
            data.CopyTo(mesh);
            return mesh;
        }

        private void Upload(MeshData data, Mesh mesh)
        {
            var isFirstUpload = mesh.vertexCount == 0;
            mesh.SetVertices(data.Vertices, 0, data.Vertices.Count, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetColors(data.Colors);
            if (isFirstUpload)
            {
                mesh.SetUVs(0, data.Uvs);
                mesh.SetTriangles(data.Triangles, 0, false);
                mesh.bounds = _canvasBounds;
            }
        }

        private void AddStrip(int index, DriftlifeRig.Part part)
        {
            var parent = part.parent < 0 ? Matrix4x4.identity : Joint(part.parent);
            var root = StripRoot(part);
            var step = SliceWidth(part);
            var overlap = Mathf.Max(part.slice[1], MinimumOverlap);
            var length = (part.area[2] - root) / part.rest.Length;
            var point = new Vector2(part.pivot[0], part.pivot[1]);
            var heading = part.heading * Mathf.Deg2Rad;
            _slices[0] = new Slice(0f, root + overlap, point - root * Direction(heading), part.heading);
            var count = 1;
            for (var column = root; column < part.area[2]; column += step)
            {
                var s = column - root + step * 0.5f;
                var angle = part.heading;
                for (var i = 0; i < part.rest.Length; i++)
                {
                    angle += (part.rest[i] * _pose.Rest + _pose.Read(index, i)) * Mathf.Clamp01(s / length - i);
                }
                _slices[count++] = new Slice(column, Mathf.Min(step + overlap, part.area[2] - column), point, angle);
                point += step * Direction(angle * Mathf.Deg2Rad);
            }

            var row = part.pivot[1] - part.origin[1];
            for (var i = count - 1; i >= 0; i--)
            {
                var slice = _slices[i];
                var transform = parent * Matrix4x4.Translate(slice.Point) * Rotation(slice.Angle);
                AddQuad(_bodyData, transform, new Vector2(0f, -row), slice.Width, part.area[3],
                    part.area[0] + slice.Column, part.area[1], s_white);
            }
        }

        private void AddQuad(MeshData mesh, Matrix4x4 transform, Vector2 origin,
            float width, float height, float sourceX, float sourceY, Color32 color)
        {
            var atlas = _rig.Definition.atlasSize;
            var left = sourceX / atlas[0];
            var right = (sourceX + width) / atlas[0];
            var top = 1f - sourceY / atlas[1];
            var bottom = 1f - (sourceY + height) / atlas[1];
            var first = mesh.AddVertex(transform.MultiplyPoint3x4(origin), new Vector2(left, top), color);
            mesh.AddVertex(transform.MultiplyPoint3x4(origin + new Vector2(width, 0f)), new Vector2(right, top), color);
            mesh.AddVertex(transform.MultiplyPoint3x4(origin + new Vector2(width, height)), new Vector2(right, bottom), color);
            mesh.AddVertex(transform.MultiplyPoint3x4(origin + new Vector2(0f, height)), new Vector2(left, bottom), color);
            mesh.AddQuad(first, first + 1, first + 2, first + 3);
        }

        private static float StripRoot(DriftlifeRig.Part part) => part.pivot[0] - part.origin[0];

        private static float SliceWidth(DriftlifeRig.Part part) => Mathf.Max(part.slice[0], MinimumSliceWidth);

        private static Vector2 Direction(float radians) => new(Mathf.Cos(radians), Mathf.Sin(radians));

        private static Matrix4x4 Rotation(float degrees) =>
            Matrix4x4.Rotate(Quaternion.AngleAxis(degrees, Vector3.forward));

        private static MaterialPropertyBlock Properties(Texture texture, Matrix4x4 projection)
        {
            var block = new MaterialPropertyBlock();
            block.SetTexture(s_texture, texture);
            block.SetMatrix(s_projection, projection);
            return block;
        }

        private static void Reserve(MeshData mesh, int quads)
        {
            mesh.Vertices.Capacity = quads * 4;
            mesh.Uvs.Capacity = quads * 4;
            mesh.Colors.Capacity = quads * 4;
            mesh.Triangles.Capacity = quads * 6;
        }

        private static Color32[][] BuildColors(DriftlifeRig.Data data)
        {
            var colors = new Color32[data.poses.Length][];
            for (var i = 0; i < colors.Length; i++)
            {
                var pose = data.poses[i];
                colors[i] = new Color32[data.parts.Length];
                Array.Fill(colors[i], s_white);
                if (pose.tintedParts != null && ColorUtility.TryParseHtmlString(pose.tint, out var tint))
                {
                    if (QualitySettings.activeColorSpace == ColorSpace.Linear)
                    {
                        tint = tint.linear;
                    }
                    tint.a = AttackTint;
                    foreach (var part in pose.tintedParts)
                    {
                        colors[i][part] = tint;
                    }
                }
            }
            return colors;
        }

        private readonly struct Slice
        {
            public Slice(float column, float width, Vector2 point, float angle)
            {
                Column = column;
                Width = width;
                Point = point;
                Angle = angle;
            }

            public readonly float Column;
            public readonly float Width;
            public readonly Vector2 Point;
            public readonly float Angle;
        }
    }
}

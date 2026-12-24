using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Collects the frame's lines, rings, glows and sparks as one mesh, so a hundred of them cost one
    /// draw call and no objects. The lists keep their memory from frame to frame.
    /// </summary>
    public sealed class ShapeBatch
    {
        /// <summary>Just above floors and the lying part of pictures.</summary>
        public const float GroundHeight = 0.05f;

        // Far enough to clear the tallest solid; an orthographic view does not show the shift.
        private const float OnTop = -8f;
        private const int GlowSides = 16;

        private readonly Vector2[] _outline = new Vector2[OutlineMath.MaxPoints];

        public List<Vector3> Vertices { get; } = new();

        public List<Color32> Colors { get; } = new();

        public List<int> Triangles { get; } = new();

        public void Clear()
        {
            Vertices.Clear();
            Colors.Clear();
            Triangles.Clear();
        }

        /// <summary>A line of constant width on screen.</summary>
        public void AddLine(Vector3 from, Vector3 to, float width, Color color)
        {
            AddLine(from, to, width, width, color, color);
        }

        public void AddLine(Vector3 from, Vector3 to, float fromWidth, float toWidth, Color fromColor, Color toColor)
        {
            var side = Vector3.Cross(to - from, IsoView.Forward).normalized;
            var first = Vertices.Count;
            Add(from + side * (fromWidth / 2f), fromColor);
            Add(to + side * (toWidth / 2f), toColor);
            Add(to - side * (toWidth / 2f), toColor);
            Add(from - side * (fromWidth / 2f), fromColor);
            AddQuad(first);
        }

        /// <summary>A line drawn over everything: beams, ropes, aim.</summary>
        public void AddTopLine(Vector3 from, Vector3 to, float width, Color color)
        {
            AddLine(IsoView.PushBack(from, OnTop), IsoView.PushBack(to, OnTop), width, color);
        }

        /// <summary>An outline on the ground that solids never hide, for everything the player must read.</summary>
        public void AddOutline(Vector2[] points, int count, bool isClosed, float width, Color color)
        {
            var segments = isClosed ? count : count - 1;
            for (var i = 0; i < segments; i++)
            {
                AddTopLine(points[i].ToWorld(GroundHeight), points[(i + 1) % count].ToWorld(GroundHeight), width, color);
            }
        }

        /// <summary>A ring lying under the thing it belongs to.</summary>
        public void AddGroundRing(Vector2 center, float radius, float width, Color color)
        {
            var count = OutlineMath.Circle(_outline, center, radius);
            for (var i = 0; i < count; i++)
            {
                AddLine(_outline[i].ToWorld(GroundHeight), _outline[(i + 1) % count].ToWorld(GroundHeight), width, color);
            }
        }

        public void AddTopRing(Vector2 center, float radius, float width, Color color)
        {
            AddOutline(_outline, OutlineMath.Circle(_outline, center, radius), true, width, color);
        }

        public void AddTopArc(Vector2 center, float radius, float share, float width, Color color)
        {
            AddOutline(_outline, OutlineMath.ScreenArc(_outline, center, radius, share), false, width, color);
        }

        public void AddGroundStrip(Vector2 from, Vector2 to, float width, Color color)
        {
            OutlineMath.Strip(_outline, from, to, width);
            AddGround(color, color);
        }

        public void AddGroundRectangle(Rect area, Color color)
        {
            OutlineMath.Rectangle(_outline, area);
            AddGround(color, color);
        }

        /// <summary>A strip brighter along its first long side than along the second.</summary>
        public void AddGroundGradient(Rect area, Color atMinX, Color atMaxX)
        {
            _outline[0] = area.min;
            _outline[1] = new Vector2(area.xMin, area.yMax);
            _outline[2] = area.max;
            _outline[3] = new Vector2(area.xMax, area.yMin);
            AddGround(atMinX, atMaxX);
        }

        /// <summary>A square facing the camera.</summary>
        public void AddSquare(Vector3 center, float size, Color color)
        {
            var right = IsoView.Right * (size / 2f);
            var up = IsoView.Up * (size / 2f);
            var first = Vertices.Count;
            Add(center - right - up, color);
            Add(center - right + up, color);
            Add(center + right + up, color);
            Add(center + right - up, color);
            AddQuad(first);
        }

        /// <summary>A round light fading to nothing at its edge.</summary>
        public void AddGlow(Vector3 center, float radius, Color color)
        {
            var edge = new Color(color.r, color.g, color.b, 0f);
            var first = Vertices.Count;
            Add(center, color);
            for (var i = 0; i < GlowSides; i++)
            {
                var angle = i * Mathf.PI * 2f / GlowSides;
                Add(center + (IsoView.Right * Mathf.Cos(angle) + IsoView.Up * Mathf.Sin(angle)) * radius, edge);
                AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % GlowSides);
            }
        }

        private void AddGround(Color start, Color end)
        {
            var first = Vertices.Count;
            Add(_outline[0].ToWorld(GroundHeight), start);
            Add(_outline[1].ToWorld(GroundHeight), start);
            Add(_outline[2].ToWorld(GroundHeight), end);
            Add(_outline[3].ToWorld(GroundHeight), end);
            AddQuad(first);
        }

        private void Add(Vector3 position, Color color)
        {
            Vertices.Add(position);
            Colors.Add(color);
        }

        private void AddQuad(int first)
        {
            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);
        }

        private void AddTriangle(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }
    }
}

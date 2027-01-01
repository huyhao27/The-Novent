using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Collects lines, rings, glows and sheets of one frame as one mesh, so a hundred of them cost one
    /// draw call and no objects. The lists keep their memory from frame to frame.
    /// </summary>
    public sealed class ShapeBatch
    {
        /// <summary>Just above floors and the lying part of pictures.</summary>
        public const float GroundHeight = 0.05f;

        // Far enough to clear the tallest solid; an orthographic view does not show the shift.
        public const float OnTop = -8f;
        private const int GlowSides = 16;
        private const int SoftSides = 14;
        // A soft ellipse keeps this share of its strength at this share of its radius.
        private const float SoftMiddle = 0.6f;
        private const float SoftMiddleAlpha = 0.55f;

        // Hundreds of soft spots are drawn every frame.
        private static readonly Vector2[] s_softCircle = Circle(SoftSides);
        private static readonly Vector2[] s_glowCircle = Circle(GlowSides);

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
            AddPoint(from + side * (fromWidth / 2f), fromColor);
            AddPoint(to + side * (toWidth / 2f), toColor);
            AddPoint(to - side * (toWidth / 2f), toColor);
            AddPoint(from - side * (fromWidth / 2f), fromColor);
            AddQuad(first);
        }

        /// <summary>A line drawn over everything: beams, ropes, aim.</summary>
        public void AddTopLine(Vector3 from, Vector3 to, float width, Color color)
        {
            AddLine(IsoView.PushBack(from, OnTop), IsoView.PushBack(to, OnTop), width, color);
        }

        /// <summary>A top line with round caps and no overlapping triangles at the joins.</summary>
        public void AddTopRoundLine(Vector3 from, Vector3 to, float width, Color color)
        {
            from = IsoView.PushBack(from, OnTop);
            to = IsoView.PushBack(to, OnTop);
            var side = Vector3.Cross(to - from, IsoView.Forward).normalized;
            var radius = width / 2f;
            if (side == Vector3.zero)
            {
                AddDisc(from, radius, color);
                return;
            }

            var along = Vector3.Cross(IsoView.Forward, side);
            AddLine(from, to, width, color);
            AddCap(from, -along * radius, side * radius, color);
            AddCap(to, along * radius, -side * radius, color);
        }

        private void AddCap(Vector3 center, Vector3 forward, Vector3 side, Color color)
        {
            const int segments = GlowSides / 2;
            var pivot = AddPoint(center, color);
            var previous = AddPoint(center + side, color);
            for (var i = 1; i <= segments; i++)
            {
                var angle = Mathf.PI * i / segments;
                var next = AddPoint(center + side * Mathf.Cos(angle) + forward * Mathf.Sin(angle), color);
                AddTriangle(pivot, previous, next);
                previous = next;
            }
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
            AddPoint(center - right - up, color);
            AddPoint(center - right + up, color);
            AddPoint(center + right + up, color);
            AddPoint(center + right - up, color);
            AddQuad(first);
        }

        public void AddDisc(Vector3 center, float radius, Color color)
        {
            var first = Vertices.Count;
            AddPoint(center, color);
            foreach (var point in s_glowCircle)
            {
                AddPoint(center + (IsoView.Right * point.x + IsoView.Up * point.y) * radius, color);
            }
            for (var i = 0; i < s_glowCircle.Length; i++)
            {
                AddTriangle(first, first + i + 1, first + (i + 1) % s_glowCircle.Length + 1);
            }
        }

        /// <summary>A round light fading to nothing at its edge.</summary>
        public void AddGlow(Vector3 center, float radius, Color color)
        {
            // Moved along the view the glow keeps its place on screen, and its lower half stays out of the floor.
            var sunk = radius * IsoView.Up.y - center.y;
            if (sunk > 0f)
            {
                center = IsoView.PushBack(center, sunk / IsoView.Forward.y);
            }
            // Light is blended, not screen colours, so an even slope would end in a visible rim.
            const float MiddleAlpha = 0.3f;
            Color32 middle = new Color(color.r, color.g, color.b, color.a * MiddleAlpha);
            Color32 edge = new Color(color.r, color.g, color.b, 0f);
            var first = AddPoint(center, color);
            for (var i = 0; i < GlowSides; i++)
            {
                var reach = (IsoView.Right * s_glowCircle[i].x + IsoView.Up * s_glowCircle[i].y) * radius;
                AddPoint(center + reach / 2f, middle);
                AddPoint(center + reach, edge);
                var here = first + 1 + i * 2;
                var next = first + 1 + (i + 1) % GlowSides * 2;
                AddTriangle(first, here, next);
                AddTriangle(here, here + 1, next + 1);
                AddTriangle(here, next + 1, next);
            }
        }

        /// <summary>A soft ellipse across the screen, turned counter-clockwise by the angle.</summary>
        public void AddSoftEllipse(Vector3 center, Vector2 radii, float angle, Color color)
        {
            var along = IsoView.Right * Mathf.Cos(angle) + IsoView.Up * Mathf.Sin(angle);
            var across = IsoView.Up * Mathf.Cos(angle) - IsoView.Right * Mathf.Sin(angle);
            along *= radii.x;
            across *= radii.y;
            Color32 middle = new Color(color.r, color.g, color.b, color.a * SoftMiddleAlpha);
            Color32 edge = new Color(color.r, color.g, color.b, 0f);
            var first = AddPoint(center, color);
            for (var i = 0; i < SoftSides; i++)
            {
                var way = along * s_softCircle[i].x + across * s_softCircle[i].y;
                AddPoint(center + way * SoftMiddle, middle);
                AddPoint(center + way, edge);
                var a = first + 1 + i * 2;
                var b = first + 1 + (i + 1) % SoftSides * 2;
                AddTriangle(first, a, b);
                AddTriangle(a, a + 1, b + 1);
                AddTriangle(a, b + 1, b);
            }
        }

        /// <summary>Shadow ellipse with the Gaussian edge of the web's 64 px reference stamp.</summary>
        public void AddBlurredEllipse(Vector3 center, Vector2 radii, float blur, float alpha)
        {
            const int Rings = 6;
            const float ReferenceRadius = 64f;
            var sigma = Mathf.Round(blur) / ReferenceRadius;
            var verticalSigma = sigma / IsoView.Squash;
            var color = new Color32(5, 5, 7, 255);
            var tint = (Color)color;
            tint.a = alpha;
            var first = AddPoint(center, tint);
            for (var ring = 0; ring < Rings; ring++)
            {
                var offset = -2f + ring * 0.8f;
                // Approximate the normal CDF across the blurred boundary.
                tint.a = ring == Rings - 1 ? 0f : alpha / (1f + Mathf.Exp(1.7f * offset));
                var x = radii.x * (1f + sigma * offset);
                var y = radii.y * (1f + verticalSigma * offset);
                var start = first + 1 + ring * SoftSides;
                for (var side = 0; side < SoftSides; side++)
                {
                    var direction = s_softCircle[side];
                    AddPoint(center + IsoView.Right * (direction.x * x) + IsoView.Up * (direction.y * y), tint);
                    var a = start + side;
                    var b = start + (side + 1) % SoftSides;
                    if (ring == 0)
                    {
                        AddTriangle(first, a, b);
                    }
                    else
                    {
                        AddTriangle(a - SoftSides, a, b);
                        AddTriangle(a - SoftSides, b, b - SoftSides);
                    }
                }
            }
        }

        /// <summary>A sheet facing the camera, one colour at its top edge and one at its bottom edge.</summary>
        public void AddSheet(Vector3 center, Vector2 half, Color top, Color bottom)
        {
            var right = IsoView.Right * half.x;
            var up = IsoView.Up * half.y;
            var first = AddPoint(center - right - up, bottom);
            AddPoint(center - right + up, top);
            AddPoint(center + right + up, top);
            AddPoint(center + right - up, bottom);
            AddQuad(first);
        }

        /// <summary>A sheet facing the camera that is clear in the middle and full in the corners.</summary>
        public void AddVignette(Vector3 center, Vector2 half, float clearRadius, float fullRadius, Color color)
        {
            const int Columns = 12;
            const int Rows = 8;
            var first = Vertices.Count;
            for (var row = 0; row <= Rows; row++)
            {
                for (var column = 0; column <= Columns; column++)
                {
                    var offset = new Vector2(
                        Mathf.Lerp(-half.x, half.x, column / (float)Columns), Mathf.Lerp(-half.y, half.y, row / (float)Rows));
                    var tint = color;
                    tint.a *= Mathf.InverseLerp(clearRadius, fullRadius, offset.magnitude);
                    AddPoint(center + IsoView.Right * offset.x + IsoView.Up * offset.y, tint);
                }
            }

            AddGridTriangles(first, Columns, Rows);
        }

        /// <summary>Joins points added row by row, columns + 1 of them in each row.</summary>
        public void AddGridTriangles(int first, int columns, int rows)
        {
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var corner = first + row * (columns + 1) + column;
                    AddTriangle(corner, corner + columns + 1, corner + columns + 2);
                    AddTriangle(corner, corner + columns + 2, corner + 1);
                }
            }
        }

        /// <summary>A strip on the ground that fades away along its length.</summary>
        public void AddGroundTrail(Vector2 from, Vector2 to, float fromWidth, float toWidth, Color color)
        {
            var along = (to - from).normalized;
            var side = new Vector2(-along.y, along.x) / 2f;
            _outline[0] = from - side * fromWidth;
            _outline[1] = from + side * fromWidth;
            _outline[2] = to + side * toWidth;
            _outline[3] = to - side * toWidth;
            AddGround(color, new Color(color.r, color.g, color.b, 0f));
        }

        /// <summary>A convex shape lying on the ground.</summary>
        public void AddGroundShape(List<Vector2> corners, Color color)
        {
            var first = Vertices.Count;
            for (var i = 0; i < corners.Count; i++)
            {
                AddPoint(corners[i].ToWorld(GroundHeight), color);
                if (i > 1)
                {
                    AddTriangle(first, first + i - 1, first + i);
                }
            }
        }

        private void AddGround(Color start, Color end)
        {
            var first = Vertices.Count;
            AddPoint(_outline[0].ToWorld(GroundHeight), start);
            AddPoint(_outline[1].ToWorld(GroundHeight), start);
            AddPoint(_outline[2].ToWorld(GroundHeight), end);
            AddPoint(_outline[3].ToWorld(GroundHeight), end);
            AddQuad(first);
        }

        /// <summary>One corner of a shape built by hand; returns its number for AddTriangle.</summary>
        public int AddPoint(Vector3 position, Color32 color)
        {
            Vertices.Add(position);
            Colors.Add(color);
            return Vertices.Count - 1;
        }

        private static Vector2[] Circle(int sides)
        {
            var points = new Vector2[sides];
            for (var i = 0; i < sides; i++)
            {
                var angle = i * Mathf.PI * 2f / sides;
                points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }

            return points;
        }

        private void AddQuad(int first)
        {
            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);
        }

        public void AddTriangle(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }
    }
}

using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>The still parts of a map as coloured triangles: ground, wrecks and rocks, the way home.</summary>
    public sealed class MapShapes
    {
        private const int CircleSides = 10;
        private const float CorridorAlpha = 0.55f;
        // Web 164 ve.mjs, in window pixels at the whole-map scale.
        private const float DashLength = 12f;
        private const float DashGap = 9f;
        private const float DashWidth = 2.5f;
        private const float DashAlpha = 0.45f;

        private readonly List<int> _triangles = new();
        private readonly List<Vector2> _outline = new();

        public List<Vector2> Points { get; } = new();

        public List<Color> Colors { get; } = new();

        public List<int> Indices { get; } = new();

        public void Build(MapScene scene, MapProjection projection, UiTheme theme)
        {
            Points.Clear();
            Colors.Clear();
            Indices.Clear();
            var ground = theme.Color(ColorRole.Panel);
            var mass = theme.Color(ColorRole.Border);
            if (scene.Outline.Count > 0)
            {
                Add(scene.Outline, projection, ground);
            }
            else
            {
                // Inside a wreck there is no shore; its rooms are the ground.
                foreach (var zone in scene.Zones)
                {
                    Add(zone.Outline, projection, ground);
                }
            }
            foreach (var hole in scene.Holes)
            {
                Add(hole, projection, mass);
            }
            foreach (var solid in scene.Geometry.Solids)
            {
                // Height 0 is an invisible wall: drawing it would promise something to see there.
                if (solid.Height > 0f && solid.IsBlocking)
                {
                    Outline(solid);
                    Add(_outline, projection, mass);
                }
            }
            AddCorridor(scene, projection, theme);
        }

        /// <summary>What lies over the fog: the way home, and on the whole map a faint dashed shore.</summary>
        public void BuildOverFog(MapScene scene, MapProjection projection, UiTheme theme, bool isDashed)
        {
            Points.Clear();
            Colors.Clear();
            Indices.Clear();
            AddCorridor(scene, projection, theme);
            if (!isDashed)
            {
                return;
            }
            var color = theme.Color(ColorRole.TextSecondary);
            color.a = DashAlpha;
            // Carried over from edge to edge, so the many short edges still read as dashes.
            var along = 0f;
            for (var i = 0; i < scene.Outline.Count; i++)
            {
                var from = projection.ToMap(scene.Outline[i]);
                var to = projection.ToMap(scene.Outline[(i + 1) % scene.Outline.Count]);
                var length = Vector2.Distance(from, to);
                if (length <= 0f)
                {
                    continue;
                }
                var step = (to - from) / length;
                var side = new Vector2(-step.y, step.x) * (DashWidth / 2f);
                for (var at = 0f; at < length;)
                {
                    var isDash = along < DashLength;
                    var run = Mathf.Min(length - at, (isDash ? DashLength : DashLength + DashGap) - along);
                    if (isDash)
                    {
                        Quad(from + step * at, from + step * (at + run), side, color);
                    }
                    at += Mathf.Max(run, 0.01f);
                    along = Mathf.Repeat(along + run, DashLength + DashGap);
                }
            }
        }

        private void AddCorridor(MapScene scene, MapProjection projection, UiTheme theme)
        {
            if (!scene.ReturnArea.HasValue)
            {
                return;
            }
            var area = scene.ReturnArea.Value;
            var corridor = theme.Color(ColorRole.Oxygen);
            corridor.a = CorridorAlpha;
            Add(new[] { area.min, new Vector2(area.xMax, area.yMin), area.max, new Vector2(area.xMin, area.yMax) }, projection, corridor);
        }

        private void Quad(Vector2 from, Vector2 to, Vector2 side, Color color)
        {
            var first = Points.Count;
            Points.Add(from - side);
            Points.Add(from + side);
            Points.Add(to + side);
            Points.Add(to - side);
            for (var i = 0; i < 4; i++)
            {
                Colors.Add(color);
            }
            foreach (var corner in new[] { 0, 1, 2, 2, 3, 0 })
            {
                Indices.Add(first + corner);
            }
        }

        private void Outline(MapSolid solid)
        {
            _outline.Clear();
            if (solid.IsCircle)
            {
                for (var i = 0; i < CircleSides; i++)
                {
                    var angle = i * 2f * Mathf.PI / CircleSides;
                    _outline.Add(solid.Center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * solid.Radius);
                }
                return;
            }
            var shape = SolidShape.Of(solid);
            for (var i = 0; i < 4; i++)
            {
                shape.Corner(i, out var x, out var z);
                _outline.Add(new Vector2((float)x, (float)z));
            }
        }

        private void Add(IReadOnlyList<Vector2> outline, MapProjection projection, Color color)
        {
            var first = Points.Count;
            foreach (var point in outline)
            {
                Points.Add(projection.ToMap(point));
                Colors.Add(color);
            }
            _triangles.Clear();
            MapTriangulator.Triangulate(outline, _triangles);
            foreach (var index in _triangles)
            {
                Indices.Add(first + index);
            }
        }
    }
}

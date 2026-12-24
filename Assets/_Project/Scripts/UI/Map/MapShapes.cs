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
            if (scene.ReturnArea.HasValue)
            {
                var area = scene.ReturnArea.Value;
                var corridor = theme.Color(ColorRole.Oxygen);
                corridor.a = CorridorAlpha;
                Add(new[] { area.min, new Vector2(area.xMax, area.yMin), area.max, new Vector2(area.xMin, area.yMax) }, projection, corridor);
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

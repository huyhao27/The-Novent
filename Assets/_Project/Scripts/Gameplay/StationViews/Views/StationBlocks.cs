using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// Gray-box blocks and floors in the station's colours. The visual factory builds the meshes; this
    /// repaints their vertices, which leaves the shared materials alone. A prefab from the catalog is
    /// placed as it is.
    /// </summary>
    public sealed class StationBlocks
    {
        private readonly IVisualFactory _factory;
        private readonly IVisualCatalog _catalog;
        private readonly StationViewsSettings _settings;
        private readonly List<MapSolid> _one = new(1);

        public StationBlocks(IVisualFactory factory, IVisualCatalog catalog, StationViewsSettings settings)
        {
            _factory = factory;
            _catalog = catalog;
            _settings = settings;
        }

        /// <summary>Builds solids of one kind under one object.</summary>
        /// <param name="light">Multiplied over the kind's colour.</param>
        public GameObject Build(IReadOnlyList<MapSolid> solids, string kind, Transform parent, Color light)
        {
            var artId = ArtOf(kind, out var art);
            var drawn = new List<MapSolid>(solids.Count);
            for (var i = 0; i < solids.Count; i++)
            {
                drawn.Add(WithKind(solids[i], artId));
            }
            var root = _factory.CreateSolids(drawn, parent);
            if (art != null && art.Prefab != null)
            {
                return root;
            }
            var color = ColorOf(kind) * light;
            var isTextured = art != null && art.TopTexture != null;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                Repaint(filter.sharedMesh, color, isTextured);
            }
            return root;
        }

        public GameObject Build(MapSolid solid, Transform parent, Color light)
        {
            _one.Clear();
            _one.Add(solid);
            return Build(_one, solid.Kind, parent, light);
        }

        /// <summary>A flat floor in the shape of an outline, textured in plane coordinates so tiles run on across spaces.</summary>
        public GameObject BuildFloor(SpaceOutline outline, string kind, float height, Transform parent, Color light)
        {
            var artId = ArtOf(kind, out var art);
            var tile = art != null && art.TopTileSize.x > 0f ? art.TopTileSize : Vector2.one;
            // A stand-in block brings the right material and frees its mesh with itself; only its shape is replaced.
            var root = _factory.CreateSolid(MapSolid.Box("Floor", artId, Vector2.zero, Vector2.one, 0f, height), parent);
            if (art != null && art.Prefab != null)
            {
                root.transform.position = outline.ToPlane(Vector2.zero).ToWorld();
                return root;
            }
            var filters = root.GetComponentsInChildren<MeshFilter>();
            for (var i = 1; i < filters.Length; i++)
            {
                filters[i].gameObject.SetActive(false);
            }
            Reshape(filters[0].sharedMesh, outline.Points, height, tile, ColorOf(kind) * light);
            return root;
        }

        private static void Reshape(Mesh mesh, Vector2[] points, float height, Vector2 tile, Color32 color)
        {
            var count = points.Length;
            var vertices = new Vector3[count];
            var uvs = new Vector2[count];
            var colors = new Color32[count];
            var triangles = new int[(count - 2) * 3];
            for (var i = 0; i < count; i++)
            {
                vertices[i] = points[i].ToWorld(height);
                uvs[i] = new Vector2(points[i].x / tile.x, points[i].y / tile.y);
                colors[i] = color;
            }
            for (var i = 0; i < count - 2; i++)
            {
                // The outline is convex and counter-clockwise; Unity shows the clockwise side.
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 2;
                triangles[i * 3 + 2] = i + 1;
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        // Vertex colours are top colour times side shade. Under a texture they are kept and multiplied; without
        // one the gray is dropped and only the shade stays, read against the brightest vertex, a top.
        private static void Repaint(Mesh mesh, Color color, bool isTextured)
        {
            var colors = mesh.colors32;
            var full = byte.MaxValue;
            if (!isTextured)
            {
                full = 1;
                foreach (var vertex in colors)
                {
                    full = Math.Max(full, vertex.g);
                }
            }
            for (var i = 0; i < colors.Length; i++)
            {
                var shade = (float)colors[i].g / full;
                colors[i] = new Color(color.r * shade, color.g * shade, color.b * shade, 1f);
            }
            mesh.colors32 = colors;
        }

        /// <summary>The kind's own catalog row, else the textures its style borrows. Art is null when there is neither.</summary>
        private string ArtOf(string kind, out VisualEntry art)
        {
            if (_catalog.TryGet(kind, VisualStates.Default, out art))
            {
                return kind;
            }
            var style = _settings.StyleOf(kind);
            if (style == null || string.IsNullOrEmpty(style.ArtId))
            {
                return kind;
            }
            _catalog.TryGet(style.ArtId, VisualStates.Default, out art);
            return style.ArtId;
        }

        private Color ColorOf(string kind)
        {
            var style = _settings.StyleOf(kind);
            return style != null ? (Color)style.Color : Color.white;
        }

        private static MapSolid WithKind(MapSolid solid, string kind)
        {
            return solid.Kind == kind
                ? solid
                : solid.IsCircle
                    ? MapSolid.Circle(solid.Id, kind, solid.Center, solid.Radius, solid.Height)
                    : MapSolid.Box(solid.Id, kind, solid.Center, solid.Size, solid.RotationDegrees, solid.Height);
        }
    }
}

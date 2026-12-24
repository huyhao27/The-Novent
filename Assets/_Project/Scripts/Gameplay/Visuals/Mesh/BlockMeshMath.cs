using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Geometry of extruded boxes, cylinders and ellipsoids. Texture coordinates are in world units
    /// divided by the tile size, so textures keep their scale on any solid.
    /// </summary>
    public static class BlockMeshMath
    {
        /// <summary>Brightness of a side face from its outward normal on the plane (art rule: west 82 %, south 56 %).</summary>
        public static float SideShade(Vector2 normal, float westShade, float southShade)
        {
            var sqr = normal.sqrMagnitude;
            // The camera never sees east or north faces, so they mirror the visible ones.
            return sqr <= 0f ? westShade : (westShade * normal.x * normal.x + southShade * normal.y * normal.y) / sqr;
        }

        public static Color32 Shade(Color32 color, float factor)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(color.r * factor),
                (byte)Mathf.RoundToInt(color.g * factor),
                (byte)Mathf.RoundToInt(color.b * factor),
                color.a);
        }

        /// <summary>A fixed texture start per id, so equal solids do not look identical. 0 to 1 on each axis.</summary>
        public static Vector2 UvOffset(string id)
        {
            var hash = Hash(id);
            return new Vector2((hash & 0xFFFF) / 65536f, (hash >> 16) / 65536f);
        }

        /// <summary>FNV-1a: string.GetHashCode may differ between runs and machines.</summary>
        public static uint Hash(string text)
        {
            var hash = 2166136261u;
            if (text != null)
            {
                for (var i = 0; i < text.Length; i++)
                {
                    hash = (hash ^ text[i]) * 16777619u;
                }
            }
            return hash;
        }

        /// <summary>Box corner on the plane. Index 0..3 runs counter-clockwise seen from above.</summary>
        public static Vector2 BoxCorner(Vector2 center, Vector2 size, float rotationDegrees, int index)
        {
            var x = (index == 1 || index == 2 ? 0.5f : -0.5f) * size.x;
            var z = (index >= 2 ? 0.5f : -0.5f) * size.y;
            var cos = Mathf.Cos(rotationDegrees * Mathf.Deg2Rad);
            var sin = Mathf.Sin(rotationDegrees * Mathf.Deg2Rad);
            return new Vector2(center.x + x * cos - z * sin, center.y + x * sin + z * cos);
        }

        public static void AddBoxTop(MeshData mesh, Vector2 center, Vector2 size, float rotationDegrees, float y,
            Vector2 tile, Vector2 offset, Color32 color)
        {
            var first = mesh.Vertices.Count;
            // Clockwise from above: 0, 3, 2, 1.
            for (var i = 0; i < 4; i++)
            {
                var corner = (4 - i) % 4;
                var point = BoxCorner(center, size, rotationDegrees, corner);
                var u = (corner == 1 || corner == 2 ? size.x : 0f) / tile.x + offset.x;
                var v = (corner >= 2 ? size.y : 0f) / tile.y + offset.y;
                mesh.AddVertex(new Vector3(point.x, y, point.y), new Vector2(u, v), color);
            }
            mesh.AddQuad(first, first + 1, first + 2, first + 3);
        }

        public static void AddBoxSides(MeshData mesh, Vector2 center, Vector2 size, float rotationDegrees,
            float bottom, float top, Vector2 tile, float uOffset, Color32 color, float westShade, float southShade)
        {
            var u = uOffset;
            for (var i = 0; i < 4; i++)
            {
                var a = BoxCorner(center, size, rotationDegrees, i);
                var b = BoxCorner(center, size, rotationDegrees, (i + 1) % 4);
                u = AddWall(mesh, a, b, bottom, top, tile, u, color, westShade, southShade);
            }
        }

        public static void AddDisc(MeshData mesh, Vector2 center, float radius, int segments, float y,
            Vector2 tile, Vector2 offset, Color32 color)
        {
            var middle = mesh.AddVertex(new Vector3(center.x, y, center.y),
                new Vector2(radius / tile.x + offset.x, radius / tile.y + offset.y), color);
            for (var i = 0; i < segments; i++)
            {
                var angle = i * 2f * Mathf.PI / segments;
                var local = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                mesh.AddVertex(new Vector3(center.x + local.x, y, center.y + local.y),
                    new Vector2((local.x + radius) / tile.x + offset.x, (local.y + radius) / tile.y + offset.y), color);
            }
            for (var i = 0; i < segments; i++)
            {
                mesh.AddTriangle(middle, middle + 1 + (i + 1) % segments, middle + 1 + i);
            }
        }

        public static void AddCylinderSides(MeshData mesh, Vector2 center, float radius, int segments,
            float bottom, float top, Vector2 tile, float uOffset, Color32 color, float westShade, float southShade)
        {
            var u = uOffset;
            for (var i = 0; i < segments; i++)
            {
                var from = i * 2f * Mathf.PI / segments;
                var to = (i + 1) * 2f * Mathf.PI / segments;
                var a = center + new Vector2(Mathf.Cos(from), Mathf.Sin(from)) * radius;
                var b = center + new Vector2(Mathf.Cos(to), Mathf.Sin(to)) * radius;
                u = AddWall(mesh, a, b, bottom, top, tile, u, color, westShade, southShade);
            }
        }

        /// <summary>A rounded body part; poles along y.</summary>
        public static void AddEllipsoid(MeshData mesh, Vector3 center, Vector3 radii, int segments, int rings, Color32 color)
        {
            var first = mesh.Vertices.Count;
            for (var ring = 0; ring <= rings; ring++)
            {
                var latitude = Mathf.PI * ring / rings - Mathf.PI / 2f;
                for (var i = 0; i <= segments; i++)
                {
                    var longitude = i * 2f * Mathf.PI / segments;
                    var position = center + new Vector3(
                        Mathf.Cos(latitude) * Mathf.Cos(longitude) * radii.x,
                        Mathf.Sin(latitude) * radii.y,
                        Mathf.Cos(latitude) * Mathf.Sin(longitude) * radii.z);
                    mesh.AddVertex(position, new Vector2((float)i / segments, (float)ring / rings), color);
                }
            }
            var stride = segments + 1;
            for (var ring = 0; ring < rings; ring++)
            {
                for (var i = 0; i < segments; i++)
                {
                    var low = first + ring * stride + i;
                    mesh.AddQuad(low, low + stride, low + stride + 1, low + 1);
                }
            }
        }

        // a → b runs counter-clockwise around the solid seen from above, so the outside is to the right of it.
        private static float AddWall(MeshData mesh, Vector2 a, Vector2 b, float bottom, float top, Vector2 tile,
            float u, Color32 color, float westShade, float southShade)
        {
            var edge = b - a;
            var normal = new Vector2(edge.y, -edge.x);
            var shaded = Shade(color, SideShade(normal, westShade, southShade));
            var next = u + edge.magnitude / tile.x;
            // Aligned to the top edge: the art is cut at the bottom when the solid is low.
            var low = 1f - (top - bottom) / tile.y;
            var first = mesh.AddVertex(new Vector3(a.x, bottom, a.y), new Vector2(u, low), shaded);
            mesh.AddVertex(new Vector3(a.x, top, a.y), new Vector2(u, 1f), shaded);
            mesh.AddVertex(new Vector3(b.x, top, b.y), new Vector2(next, 1f), shaded);
            mesh.AddVertex(new Vector3(b.x, bottom, b.y), new Vector2(next, low), shaded);
            mesh.AddQuad(first, first + 1, first + 2, first + 3);
            return next;
        }
    }
}

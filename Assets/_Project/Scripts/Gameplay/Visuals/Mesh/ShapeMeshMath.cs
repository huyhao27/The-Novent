using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Flat shapes on the XZ plane around the origin, facing up.</summary>
    public static class ShapeMeshMath
    {
        private const float FullTurn = 360f;

        /// <summary>A disc, ring or sector centred on +z when the angle is below 360.</summary>
        public static void AddSector(MeshData mesh, float innerRadius, float outerRadius, float angleDegrees,
            int segments, Color32 color)
        {
            var angle = Mathf.Clamp(angleDegrees, 0f, FullTurn) * Mathf.Deg2Rad;
            var start = -angle / 2f;
            var first = mesh.Vertices.Count;
            var inner = Mathf.Max(0f, innerRadius);
            for (var i = 0; i <= segments; i++)
            {
                var a = start + angle * i / segments;
                var direction = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                mesh.AddVertex(direction * inner, Vector2.zero, color);
                mesh.AddVertex(direction * outerRadius, Vector2.one, color);
            }
            for (var i = 0; i < segments; i++)
            {
                var v = first + i * 2;
                if (inner > 0f)
                {
                    mesh.AddQuad(v, v + 1, v + 3, v + 2);
                }
                else
                {
                    mesh.AddTriangle(v, v + 1, v + 3);
                }
            }
        }

        /// <summary>A rectangle from the origin to length along +z.</summary>
        public static void AddStrip(MeshData mesh, float length, float width, Color32 color)
        {
            var half = width / 2f;
            var first = mesh.AddVertex(new Vector3(-half, 0f, 0f), new Vector2(0f, 0f), color);
            mesh.AddVertex(new Vector3(-half, 0f, length), new Vector2(0f, 1f), color);
            mesh.AddVertex(new Vector3(half, 0f, length), new Vector2(1f, 1f), color);
            mesh.AddVertex(new Vector3(half, 0f, 0f), new Vector2(1f, 0f), color);
            mesh.AddQuad(first, first + 1, first + 2, first + 3);
        }
    }
}

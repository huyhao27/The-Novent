using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Vertex lists built by plain code, turned into a Unity mesh at the last moment.</summary>
    public sealed class MeshData
    {
        private const int MaxShortVertices = 65535;

        public readonly List<Vector3> Vertices = new();
        public readonly List<Vector2> Uvs = new();
        public readonly List<Color32> Colors = new();
        public readonly List<int> Triangles = new();

        public void Clear()
        {
            Vertices.Clear();
            Uvs.Clear();
            Colors.Clear();
            Triangles.Clear();
        }

        public int AddVertex(Vector3 position, Vector2 uv, Color32 color)
        {
            Vertices.Add(position);
            Uvs.Add(uv);
            Colors.Add(color);
            return Vertices.Count - 1;
        }

        /// <summary>Front face is the side from which a, b, c run clockwise.</summary>
        public void AddTriangle(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }

        /// <summary>Corners in clockwise order as seen from the front.</summary>
        public void AddQuad(int a, int b, int c, int d)
        {
            AddTriangle(a, b, c);
            AddTriangle(a, c, d);
        }

        public void CopyTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = Vertices.Count > MaxShortVertices ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(Vertices);
            mesh.SetUVs(0, Uvs);
            mesh.SetColors(Colors);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
        }
    }
}

using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// A dark sheet with a soft hole around the player. It is drawn after solids and before every picture,
    /// so things to take and things that hurt keep their daylight colours.
    /// </summary>
    public sealed class NightView : TripView
    {
        private const int Sides = 48;
        private const int FadeRings = 8;
        private const int DrawOrder = (int)RenderQueue.AlphaTest - 50;

        // Wider than any screen, measured from a player who may stand near its edge.
        private const float Outside = 80f;

        // Between the camera and the tallest solid.
        private const float TowardsCamera = -40f;

        private Transform _sheet;
        private Mesh _mesh;
        private Material _material;

        public NightView(TripViewKit kit)
            : base(kit)
        {
            if (kit.IsNight)
            {
                Create();
            }
        }

        public override void Refresh(in TripFrame frame)
        {
            if (_sheet != null)
            {
                _sheet.position = IsoView.PushBack(Kit.LocalPosition.ToWorld(), TowardsCamera);
            }
        }

        public override void Dispose()
        {
            if (_mesh != null)
            {
                Object.Destroy(_mesh);
                Object.Destroy(_material);
            }
        }

        private void Create()
        {
            var night = Kit.Settings.Night;
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            for (var ring = 0; ring <= FadeRings + 1; ring++)
            {
                var radius = ring > FadeRings ? Outside : Mathf.Lerp(night.LightRadius, night.LightReach, ring / (float)FadeRings);
                var color = night.Color;
                color.a = NightLook.DarknessAt(radius, night);
                AddRing(ring, radius, color, vertices, colors, triangles);
            }
            _mesh = new Mesh { name = "Night" };
            _mesh.SetVertices(vertices);
            _mesh.SetColors(colors);
            _mesh.SetTriangles(triangles, 0);

            _material = new Material(Kit.ShapeShader) { renderQueue = DrawOrder };
            var sheet = new GameObject("Night");
            sheet.transform.SetParent(Kit.Root, false);
            sheet.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = sheet.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _sheet = sheet.transform;
        }

        private static void AddRing(int ring, float radius, Color color, List<Vector3> vertices, List<Color32> colors, List<int> triangles)
        {
            for (var side = 0; side < Sides; side++)
            {
                var angle = side * Mathf.PI * 2f / Sides;
                // A circle on the plane looks flattened from this camera.
                vertices.Add((IsoView.Right * Mathf.Cos(angle) + IsoView.Up * (Mathf.Sin(angle) * IsoView.Squash)) * radius);
                colors.Add(color);
                if (ring == 0)
                {
                    continue;
                }
                var next = (side + 1) % Sides;
                var outer = ring * Sides;
                var inner = outer - Sides;
                triangles.Add(inner + side);
                triangles.Add(outer + side);
                triangles.Add(outer + next);
                triangles.Add(inner + side);
                triangles.Add(outer + next);
                triangles.Add(inner + next);
            }
        }
    }
}

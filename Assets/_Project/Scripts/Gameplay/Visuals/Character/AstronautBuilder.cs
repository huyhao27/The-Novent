using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Shapes of the stand-in astronaut, after the character sheet: big helmet, short legs, a pack on
    /// the back and one accent colour per player. Total height 1 u.
    /// </summary>
    public sealed class AstronautBuilder
    {
        public const float HipHeight = 0.3f;

        private const int Segments = 14;
        private const int Rings = 8;
        private const float ShoulderHeight = 0.25f;

        public static readonly Vector3 HandOffset = new Vector3(0f, -0.25f, 0.02f);

        private static readonly Color32 s_suit = new Color32(232, 228, 220, 255);
        private static readonly Color32 s_dark = new Color32(52, 56, 84, 255);
        private static readonly Color32 s_pack = new Color32(139, 143, 168, 255);
        private static readonly Color32 s_visor = new Color32(30, 42, 84, 255);
        private static readonly Color32 s_glint = new Color32(150, 190, 235, 255);

        private readonly VisualAssets _assets;
        private readonly Color32 _accent;
        private readonly MeshData _data = new();

        public AstronautBuilder(VisualAssets assets, Color accent)
        {
            _assets = assets;
            _accent = accent;
        }

        public Transform Joint(string name, Transform parent, Vector3 position)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        /// <summary>Torso, pack and head, around a pivot at the hips; they top out at 0.7 above it.</summary>
        public void BuildTorso(Transform torso)
        {
            Ball(new Vector3(0f, 0.14f, 0f), new Vector3(0.15f, 0.17f, 0.12f), s_suit);
            Box(new Vector3(0f, 0.02f, 0f), new Vector3(0.25f, 0.05f, 0.19f), s_dark);
            Box(new Vector3(0f, 0.17f, 0.11f), new Vector3(0.11f, 0.08f, 0.04f), _accent);
            Box(new Vector3(0f, 0.17f, -0.15f), new Vector3(0.21f, 0.23f, 0.11f), s_pack);
            Box(new Vector3(0f, 0.25f, -0.21f), new Vector3(0.1f, 0.03f, 0.02f), _accent);
            // Scarf-like collar in the player colour, readable from above.
            Ball(new Vector3(0f, 0.3f, 0f), new Vector3(0.14f, 0.045f, 0.13f), _accent);
            Ball(new Vector3(0f, 0.47f, 0f), new Vector3(0.2f, 0.19f, 0.19f), s_suit);
            // The visor stands proud of the helmet and is tipped up so the pitched camera sees it.
            Ball(new Vector3(0f, 0.48f, 0.09f), new Vector3(0.155f, 0.125f, 0.125f), s_visor);
            Ball(new Vector3(-0.06f, 0.54f, 0.19f), new Vector3(0.035f, 0.022f, 0.02f), s_glint);
            Box(new Vector3(0.14f, 0.64f, -0.05f), new Vector3(0.015f, 0.1f, 0.015f), s_dark);
            Ball(new Vector3(0.14f, 0.69f, -0.05f), new Vector3(0.022f, 0.022f, 0.022f), _accent);
            Attach("Mesh", torso);
        }

        public Transform BuildArm(Transform torso, float side)
        {
            var shoulder = Joint(side < 0f ? "LeftArm" : "RightArm", torso,
                new Vector3(side * 0.165f, ShoulderHeight, 0f));
            Ball(new Vector3(0f, -0.1f, 0f), new Vector3(0.055f, 0.125f, 0.055f), s_suit);
            Box(new Vector3(0f, -0.13f, 0f), new Vector3(0.115f, 0.035f, 0.115f), _accent);
            Ball(new Vector3(0f, -0.23f, 0f), new Vector3(0.055f, 0.055f, 0.055f), s_dark);
            Attach("Mesh", shoulder);
            return shoulder;
        }

        public Transform BuildLeg(Transform body, float side)
        {
            var hip = Joint(side < 0f ? "LeftLeg" : "RightLeg", body, new Vector3(side * 0.075f, HipHeight, 0f));
            Ball(new Vector3(0f, -0.11f, 0f), new Vector3(0.068f, 0.14f, 0.068f), s_suit);
            Box(new Vector3(0f, -0.17f, 0f), new Vector3(0.13f, 0.03f, 0.13f), _accent);
            Box(new Vector3(0f, -0.26f, 0.015f), new Vector3(0.12f, 0.08f, 0.16f), s_dark);
            Attach("Mesh", hip);
            return hip;
        }

        private void Ball(Vector3 center, Vector3 radii, Color32 color)
        {
            BlockMeshMath.AddEllipsoid(_data, center, radii, Segments, Rings, color);
        }

        // Unshaded here: the toon shader lights by the face direction, which follows the body as it turns.
        private void Box(Vector3 center, Vector3 size, Color32 color)
        {
            var plane = new Vector2(center.x, center.z);
            var footprint = new Vector2(size.x, size.z);
            var bottom = center.y - size.y / 2f;
            var top = center.y + size.y / 2f;
            BlockMeshMath.AddBoxTop(_data, plane, footprint, 0f, top, Vector2.one, Vector2.zero, color);
            BlockMeshMath.AddBoxSides(_data, plane, footprint, 0f, bottom, top, Vector2.one, 0f, color, 1f, 1f);
        }

        private void Attach(string name, Transform parent)
        {
            var renderer = VisualAssets.CreateRenderer(name, parent, out var filter);
            var mesh = new Mesh { name = parent.name };
            _data.CopyTo(mesh);
            mesh.RecalculateNormals();
            filter.sharedMesh = mesh;
            renderer.sharedMaterial = _assets.Toon;
            renderer.gameObject.AddComponent<OwnedMesh>().Mesh = mesh;
            _data.Clear();
        }
    }
}

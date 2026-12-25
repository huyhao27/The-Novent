using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Visuals
{
    public sealed class MeshMathTests
    {
        private const float Tolerance = 1e-4f;

        private static readonly Color32 s_white = new Color32(255, 255, 255, 255);

        [TestCase(0f)]
        [TestCase(37f)]
        public void Box_AnyRotation_FacesPointOutwards(float rotation)
        {
            var mesh = new MeshData();
            var center = new Vector2(10f, -4f);
            BlockMeshMath.AddBoxTop(mesh, center, new Vector2(3f, 2f), rotation, 1.5f, Vector2.one, Vector2.zero, s_white);
            BlockMeshMath.AddBoxSides(mesh, center, new Vector2(3f, 2f), rotation, 0f, 1.5f, Vector2.one, 0f, s_white, 0.82f, 0.56f);

            Assert.That(mesh.Triangles.Count, Is.EqualTo(30));
            AssertOutward(mesh, new Vector3(center.x, 0.75f, center.y));
        }

        [Test]
        public void Cylinder_AndEllipsoid_FacesPointOutwards()
        {
            var cylinder = new MeshData();
            BlockMeshMath.AddDisc(cylinder, Vector2.zero, 2f, 12, 1f, Vector2.one, Vector2.zero, s_white);
            BlockMeshMath.AddCylinderSides(cylinder, Vector2.zero, 2f, 12, 0f, 1f, Vector2.one, 0f, s_white, 0.82f, 0.56f);
            AssertOutward(cylinder, new Vector3(0f, 0.5f, 0f));

            var ball = new MeshData();
            BlockMeshMath.AddEllipsoid(ball, Vector3.up, new Vector3(1f, 2f, 1f), 10, 6, s_white);
            AssertOutward(ball, Vector3.up);
        }

        [Test]
        public void FlatShapes_FaceUp()
        {
            var mesh = new MeshData();
            ShapeMeshMath.AddSector(mesh, 0f, 3f, 90f, 8, s_white);
            ShapeMeshMath.AddSector(mesh, 2f, 3f, 360f, 8, s_white);
            ShapeMeshMath.AddStrip(mesh, 4f, 1f, s_white);

            for (var i = 0; i < mesh.Triangles.Count; i += 3)
            {
                Assert.That(Normal(mesh, i).y, Is.GreaterThan(0f), "triangle " + i / 3);
            }
        }

        [Test]
        public void SideShade_VisibleFaces_FollowArtRule()
        {
            Assert.That(BlockMeshMath.SideShade(Vector2.left, 0.82f, 0.56f), Is.EqualTo(0.82f).Within(Tolerance));
            Assert.That(BlockMeshMath.SideShade(Vector2.down, 0.82f, 0.56f), Is.EqualTo(0.56f).Within(Tolerance));
        }

        [Test]
        public void BoxSides_LowSolid_CutsTextureFromBelow()
        {
            var mesh = new MeshData();
            BlockMeshMath.AddBoxSides(mesh, Vector2.zero, new Vector2(4f, 4f), 0f, 0f, 1.25f, new Vector2(4f, 2.5f), 0f, s_white, 1f, 1f);

            Assert.That(mesh.Uvs[1].y, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(mesh.Uvs[0].y, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(mesh.Uvs[3].x - mesh.Uvs[0].x, Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void UvOffset_SameId_IsStableAndInRange()
        {
            var first = BlockMeshMath.UvOffset("G-M01:P3");

            Assert.That(BlockMeshMath.UvOffset("G-M01:P3"), Is.EqualTo(first));
            Assert.That(BlockMeshMath.UvOffset("G-M01:P4"), Is.Not.EqualTo(first));
            Assert.That(first.x, Is.InRange(0f, 1f));
            Assert.That(first.y, Is.InRange(0f, 1f));
        }

        [Test]
        public void Billboard_SeenByCamera_MatchesPictureAndStaysAboveGround()
        {
            var mesh = new MeshData();
            BillboardMeshMath.Build(mesh, new Vector2(200f, 300f), new Vector2(100f, 100f), 100f, new Rect(0f, 0f, 1f, 1f), false, false);
            var cameraUp = CameraUp();

            foreach (var vertex in mesh.Vertices)
            {
                Assert.That(vertex.y, Is.GreaterThanOrEqualTo(BillboardMeshMath.GroundLift - Tolerance));
            }
            // Bottom left and top left corners, as screen offsets from the pivot.
            var low = mesh.Vertices[0] - Vector3.up * BillboardMeshMath.GroundLift;
            var high = mesh.Vertices[5] - Vector3.up * BillboardMeshMath.GroundLift;
            Assert.That(Vector3.Dot(low, IsoProjection.Right), Is.EqualTo(-1f).Within(Tolerance));
            Assert.That(Vector3.Dot(low, cameraUp), Is.EqualTo(-1f).Within(Tolerance));
            Assert.That(Vector3.Dot(high, cameraUp), Is.EqualTo(2f).Within(Tolerance));
        }

        [Test]
        public void Billboard_PaintedFloor_LiesUnderWhatStandsOnIt()
        {
            var floor = new MeshData();
            var size = new Vector2(100f, 100f);
            BillboardMeshMath.Build(floor, size, size / 2f, 100f, new Rect(0f, 0f, 1f, 1f), true, false);

            foreach (var vertex in floor.Vertices)
            {
                Assert.That(vertex.y, Is.GreaterThan(0f).And.LessThan(BillboardMeshMath.GroundLift / 2f));
            }
        }

        [Test]
        public void Billboard_Flipped_MirrorsAroundPivot()
        {
            var mesh = new MeshData();
            BillboardMeshMath.Build(mesh, new Vector2(100f, 100f), Vector2.zero, 100f, new Rect(0f, 0f, 1f, 1f), false, true);

            Assert.That(Vector3.Dot(mesh.Vertices[0], IsoProjection.Right), Is.EqualTo(-1f).Within(Tolerance));
            Assert.That(mesh.Uvs[0].x, Is.EqualTo(1f));
        }

        [Test]
        public void Poses_Walk_SwingsLegsInOpposition()
        {
            var joints = CharacterPoses.Evaluate(CharacterPose.Walk, 0f, 0.2f);

            Assert.That(joints.LeftLeg, Is.EqualTo(-joints.RightLeg));
            Assert.That(CharacterPoses.Evaluate(CharacterPose.Dash, 0f).Lean,
                Is.GreaterThan(CharacterPoses.Evaluate(CharacterPose.Fly, 0f).Lean));
        }

        // Up vector of a camera pitched and yawed like the game's.
        private static Vector3 CameraUp()
        {
            var pitch = IsoProjection.PitchDegrees * Mathf.Deg2Rad;
            return IsoProjection.Away * Mathf.Sin(pitch) + Vector3.up * Mathf.Cos(pitch);
        }

        private static Vector3 Normal(MeshData mesh, int index)
        {
            var a = mesh.Vertices[mesh.Triangles[index]];
            var b = mesh.Vertices[mesh.Triangles[index + 1]];
            var c = mesh.Vertices[mesh.Triangles[index + 2]];
            return Vector3.Cross(b - a, c - a);
        }

        private static void AssertOutward(MeshData mesh, Vector3 middle)
        {
            for (var i = 0; i < mesh.Triangles.Count; i += 3)
            {
                var normal = Normal(mesh, i);
                // Ellipsoid poles have zero-area triangles.
                if (normal.sqrMagnitude < 1e-10f)
                {
                    continue;
                }
                var centre = (mesh.Vertices[mesh.Triangles[i]] + mesh.Vertices[mesh.Triangles[i + 1]]
                    + mesh.Vertices[mesh.Triangles[i + 2]]) / 3f;
                Assert.That(Vector3.Dot(normal, centre - middle), Is.GreaterThan(0f), "triangle " + i / 3);
            }
        }
    }
}

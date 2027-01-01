using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using UnityEngine;
using static Novent.Gameplay.TripViews.BossShape;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Phase 2: where every part stands this frame, a port of datThan2 in web 164 trum-3d/khoi.mjs and dat in
    /// khoi-2.mjs. Body, mouth and teeth are the phase 1 meshes, the rest is ScrapmawPhase2.bytes.
    /// </summary>
    public sealed partial class ScrapmawBody
    {
        private const int Tubes = 8;
        private const int ClawTubeRings = 15;
        private const int ClawTube = 5;
        private const int Chest = 6, Crystal = 7, CrystalOutline = 8;
        private const int Inside = 5;

        // Own matrices (themPha2): three claws, seven spikes, three wrist rings, two shell doors, three stumps.
        private const int Tip = 0, Spike = 3, Wrist = 10, Door = 13, Stump = 15, Many = 18;

        private const float GlowRadius = 1.08f;

        private static readonly double[] s_clawPlaces = { 0, 0.09, 0.18, 0.27, 0.35, 0.38, 0.41, 0.5, 0.6, 0.67, 0.7, 0.73, 0.82, 0.91, 1 };
        private static readonly double[] s_spikes = { 0.27, 0.34, 0.41, 0.48, 0.55, 0.62, 0.69 };
        private static readonly (double v, double a)[] s_stumps = { (0.42, -62), (0.55, 52), (0.63, -40) };
        // Hinge of each shell door: place on the body, angle round it.
        private static readonly (double v, double a)[] s_hinges = { (0.79, -91), (0.79, 91) };
        private const double DoorOpen = 64;
        private const double ChestPlace = 0.76, ChestRadius = 0.76, CrystalDepth = 0.26;

        private static readonly int s_pha = Shader.PropertyToID("_Pha");
        private static readonly int s_thung = Shader.PropertyToID("_Thung");
        private static readonly int s_thungDir = Shader.PropertyToID("_ThungDir");
        private static readonly int s_mon = Shader.PropertyToID("_Mon");
        private static readonly int s_cracks = Shader.PropertyToID("_CoreCracks");
        private static readonly int s_beat = Shader.PropertyToID("_CoreBeat");
        private static readonly int s_glow = Shader.PropertyToID("_Glow");

        private readonly Part[] _second;
        private readonly Shader _coreSkin;
        private readonly BossTube _body2 = new(BodyRings);
        private readonly BossTube[] _claws2 = { new(ClawTubeRings), new(ClawTubeRings), new(ClawTubeRings) };
        private readonly P4[] _hang = new P4[BodyRings];
        private readonly P4[] _clawRings = new P4[ClawTubeRings];
        private readonly P4[] _curve = new P4[4];
        private readonly Matrix4x4[] _many = new Matrix4x4[Many];
        private readonly double _restLength = RestLength();
        private static readonly int s_pale = Shader.PropertyToID("_Xin");

        private readonly Vector3[] _doorCentre = new Vector3[2];
        private readonly Quaternion[] _doorFlat = new Quaternion[2];
        private Matrix4x4 _chest, _crystal, _mouth;
        private Mesh _glow;
        private Material _glowMaterial;
        private readonly Vector3[] _glowCorners = new Vector3[4];

        private static double RestLength()
        {
            var body = BossShape2.Base[0].Body;
            const int steps = 64;
            double length = 0;
            var last = Cong(body, 0);
            for (var i = 1; i <= steps; i++)
            {
                var at = Cong(body, i / (double)steps);
                length += BossShape2.Len3(at - last);
                last = at;
            }
            return length;
        }

        // Centre and facing of each shell door in its hinge frame, to lay it flat once it has flown off.
        private void MeasureDoors()
        {
            var sum = new Vector3[2];
            var way = new Vector3[2];
            var count = new int[2];
            var marks = new List<Vector4>();
            foreach (var part in _second)
            {
                if (part.IsTube)
                {
                    continue;
                }
                var points = part.Mesh.vertices;
                var normals = part.Mesh.normals;
                part.Mesh.GetUVs(3, marks);
                for (var i = 0; i < marks.Count; i++)
                {
                    var door = (int)(marks[i].w + 0.5f) - 1 - Door;
                    if (door is 0 or 1)
                    {
                        sum[door] += points[i];
                        way[door] += normals[i];
                        count[door]++;
                    }
                }
            }
            for (var i = 0; i < 2; i++)
            {
                _doorCentre[i] = sum[i] / Math.Max(1, count[i]);
                _doorFlat[i] = Quaternion.AngleAxis((float)((i == 0 ? 0.5 : 2.2) / Rad), Vector3.up)
                    * Quaternion.FromToRotation(way[i].normalized, Vector3.up);
            }
        }

        private void InitSecond()
        {
            MeasureDoors();
            _glow = new Mesh { name = "ScrapmawGlow" };
            _glow.MarkDynamic();
            _glow.SetVertices(_glowCorners);
            _glow.SetUVs(0, new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) });
            _glow.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            _glowMaterial = new Material(_coreSkin) { renderQueue = 2403 };
            _glowMaterial.SetShaderPassEnabled("UniversalForward", false);
            _glowMaterial.SetShaderPassEnabled("SRPDefaultUnlit", false);
        }

        private void DisposeSecond()
        {
            foreach (var part in _second)
            {
                UnityEngine.Object.Destroy(part.Mesh);
                UnityEngine.Object.Destroy(part.Material);
                UnityEngine.Object.Destroy(part.Shadow);
            }
            UnityEngine.Object.Destroy(_glow);
            UnityEngine.Object.Destroy(_glowMaterial);
        }

        private static Vector3 Three(P4 p) => new((float)p.X, (float)p.Y, (float)-p.Z);

        private static Matrix4x4 Basis(Vector3 x, Vector3 y, Vector3 z, Vector3 at) =>
            new(new Vector4(x.x, x.y, x.z, 0), new Vector4(y.x, y.y, y.z, 0), new Vector4(z.x, z.y, z.z, 0), new Vector4(at.x, at.y, at.z, 1));

        private static Vector3 Ring(float[] data, int i, float f) => Vector3.LerpUnclamped(
            new Vector3(data[i * 4], data[i * 4 + 1], data[i * 4 + 2]),
            new Vector3(data[i * 4 + 4], data[i * 4 + 5], data[i * 4 + 6]), f);

        // khung: a frame on the skin at place v, angle a round the tube: point on the skin, along, outwards, side.
        private void Skin(double v, double a, out Vector3 p, out Vector3 t, out Vector3 n, out Vector3 b)
        {
            var i = 0;
            while (i < BodyRings - 2 && BodyPlaces[i + 1] < v)
            {
                i++;
            }
            var f = (float)((v - BodyPlaces[i]) / (BodyPlaces[i + 1] - BodyPlaces[i]));
            t = Ring(_body2.D, i, f).normalized;
            var up = Ring(_body2.L, i, f);
            up = (up - t * Vector3.Dot(up, t)).normalized;
            n = up * (float)Math.Cos(a * Rad) + Vector3.Cross(up, t) * (float)Math.Sin(a * Rad);
            var radius = Mathf.LerpUnclamped(_body2.H[i * 4 + 3], _body2.H[i * 4 + 7], f);
            p = Ring(_body2.H, i, f) + n * radius;
            b = Vector3.Cross(t, n);
        }

        private Matrix4x4 OnSkin(double v, double a)
        {
            Skin(v, a, out var p, out var t, out var n, out var b);
            return Basis(t, n, b, p);
        }

        /// <summary>The leaving scene, starting from the coil phase 1 was last drawn with.</summary>
        public BossLeave LeaveFrom(BossPose coil)
        {
            var mouth = new P4(_frame.HongX, _frame.HongY, -_frame.HongZ);
            return new BossLeave(coil.Body, mouth, coil.Mat, DauNgua - coil.Cui, coil.Ham);
        }

        /// <param name="centre">Where the rules have it, the rings are around this.</param>
        /// <param name="pillar">The pillar of the room, which stays behind.</param>
        public void Draw(BossPose2 pose, Vector2 centre, Vector2 pillar)
        {
            var shape = pose.Shape;
            var ground = new Vector3(centre.x, 0f, centre.y);
            var mouth = shape.Head;
            var nod = shape.Tilt;
            var hx = Math.Cos(pose.Mat) * Math.Cos(nod);
            var hy = Math.Sin(nod);
            var hz = Math.Sin(pose.Mat) * Math.Cos(nod);

            // chumCo: the neck gathers behind the mouth.
            var from = pose.GatherFrom;
            var back = pose.GatherBack;
            var grown = Math.Max(0.001, pose.Grown);
            var scale = Matrix4x4.Scale(Vector3.one * (float)grown);
            var spread = 1 - back / ((1 - from) * shape.Length);
            for (var i = 0; i < BodyRings; i++)
            {
                var v = BodyPlaces[i];
                var q = shape.Body[i];
                if (v > from)
                {
                    var w = Mem((v - from) / (1 - from));
                    var behind = back + (1 - v) * shape.Length * spread;
                    q.X += (mouth.X - hx * behind - q.X) * w;
                    q.Y += (mouth.Y - hy * behind - q.Y) * w;
                    q.Z += (mouth.Z - hz * behind - q.Z) * w;
                }
                _hang[i] = q;
            }
            _body2.Set(_hang, true, shape.Back);
            var step = (BodyRings - 4) / (double)(BossFrame.Spheres - 1);
            for (var i = 0; i < BossFrame.Spheres; i++)
            {
                var q = _hang[3 + (int)Math.Floor(i * step + 0.5)];
                _around[i] = new Vector4((float)q.X, (float)q.Y, (float)-q.Z, (float)q.W);
            }

            var turn = Goc(pose.Mat + Math.PI / 2);
            var pale = (float)pose.Pale;
            var open = (float)((pose.Ham > 1 ? pose.Ham : 0.6 + 0.4 * pose.Ham) * NO);
            _mouth = Matrix4x4.Translate(Three(mouth)) * Turn(turn, Vector3.up) * Turn(-nod, Vector3.right)
                * Matrix4x4.Scale(new Vector3(open * (1f + 0.1f * pale), open * (1f - 0.3f * pale), (float)NO));

            for (var t = 0; t < BossShape2.Claws; t++)
            {
                var k = shape.Arms[t];
                Array.Copy(k, _curve, 4);
                for (var i = 0; i < ClawTubeRings; i++)
                {
                    var q = Cong(_curve, s_clawPlaces[i]);
                    // Still growing out of the shoulder.
                    _clawRings[i] = pose.Grown < 1
                        ? new P4(k[0].X + (q.X - k[0].X) * grown, k[0].Y + (q.Y - k[0].Y) * grown, k[0].Z + (q.Z - k[0].Z) * grown, q.W * grown)
                        : q;
                }
                _claws2[t].Set(_clawRings);

                // khungMong: root at the wrist, z to the tip, x the way the forearm is heading.
                var wrist = Three(k[3]);
                var z = Three(k[4]) - wrist;
                var length = z.magnitude;
                z /= length;
                var heading = (wrist - Three(k[2])).normalized;
                var x = (heading - z * Vector3.Dot(heading, z)).normalized;
                var y = Vector3.Cross(z, x);
                if (pose.Grown < 1)
                {
                    wrist = Vector3.LerpUnclamped(wrist, Three(k[0]), (float)(1 - grown));
                }
                _many[Tip + t] = Basis(x, y, z * (length / (float)BossShape2.Arms[t].Claw), wrist) * scale;
                _many[Wrist + t] = Basis(x, y, z, wrist) * scale;
            }
            for (var i = 0; i < s_spikes.Length; i++)
            {
                _many[Spike + i] = OnSkin(s_spikes[i], 0) * scale;
            }
            for (var i = 0; i < s_stumps.Length; i++)
            {
                _many[Stump + i] = OnSkin(s_stumps[i].v, s_stumps[i].a) * scale;
            }
            for (var i = 0; i < s_hinges.Length; i++)
            {
                var (v, a) = s_hinges[i];
                _many[Door + i] = OnSkin(v, a) * scale * Matrix4x4.Scale(Vector3.one * (float)shape.Puff)
                    * Turn(Math.Sign(a) * DoorOpen * pose.Vo * Rad, Vector3.right);
            }

            var fallen = (float)pose.WingsOff;
            for (var i = 0; i < 2 && fallen > 0f; i++)
            {
                var hinge = _many[Door + i];
                var at = Vector3.LerpUnclamped(hinge.MultiplyPoint3x4(_doorCentre[i]), Three(pose.Wings[i]), fallen)
                    + Vector3.up * (1.2f * Mathf.Sin(Mathf.PI * fallen));
                _many[Door + i] = Matrix4x4.TRS(at, Quaternion.Slerp(hinge.rotation, _doorFlat[i], fallen), Vector3.one)
                    * Matrix4x4.Translate(-_doorCentre[i]);
            }

            var isOpen = !pose.IsArmoured && pose.Vo > 0.02;
            Skin(ChestPlace, 180, out var chestAt, out var along, out var outwards, out _);
            _chest = Basis(Vector3.Cross(along, outwards), along, outwards, chestAt);
            _crystal = _chest * Matrix4x4.Translate(new Vector3(0f, 0f, (float)(-CrystalDepth * NO)));

            Shader.SetGlobalFloat(s_pale, pale);
            Shader.SetGlobalVector(s_pillar, ground);
            Shader.SetGlobalFloat(s_pha, pose.IsArmoured ? 0f : 1f);
            Shader.SetGlobalVector(s_thung, new Vector4(chestAt.x, chestAt.y, chestAt.z, isOpen ? (float)(ChestRadius * NO) : -1f));
            Shader.SetGlobalVector(s_thungDir, outwards);
            Shader.SetGlobalVector(s_hong, new Vector4((float)mouth.X, (float)mouth.Y, (float)-mouth.Z, (float)(DauR * NO)));
            Shader.SetGlobalVector(s_hongDir, new Vector3((float)hx, (float)hy, (float)-hz));
            Shader.SetGlobalVectorArray(s_around, _around);
            var breath = pose.Tho.HasValue ? 0.05 * NhipTho(pose.Tho.Value - 0.35) : 0;
            Shader.SetGlobalFloat(s_teethBig, (float)(pose.Xoe + breath));
            Shader.SetGlobalFloat(s_teethSmall, (float)(pose.Xoe * 0.6 + breath));
            White[8] = (float)pose.Flash;
            Shader.SetGlobalFloatArray(s_white, White);
            Shader.SetGlobalFloat(s_cracks, pose.Cracks);
            Shader.SetGlobalFloat(s_beat, (float)Math.Max(0, (pose.CoreGlow - 0.4) / 0.6));

            Fill(0, _body2);
            for (var t = 0; t < BossShape2.Claws; t++)
            {
                Fill(ClawTube + t, _claws2[t]);
            }

            var around = new Bounds(ground, Vector3.one * Reach);
            DrawPillar(new Vector3(pillar.x, 0f, pillar.y), around);
            // The body skin and the mouth with its teeth are shared with phase 1; its plates and spots stay behind,
            // but for the moment of leaving the nest before they drop.
            foreach (var part in _parts)
            {
                if (part.Index == 0 && (!part.IsTube || part.IsSkin || pose.IsArmoured))
                {
                    Show(part, around, _mouth);
                }
            }
            var hasCore = pose.Cracks < 4;
            foreach (var part in _second)
            {
                if (pose.IsArmoured)
                {
                    break;
                }
                var isChest = !part.IsTube && part.Index >= Chest;
                if (((isChest || part.IsInside) && !isOpen) || (!part.IsTube && part.Index >= Crystal && !hasCore))
                {
                    continue;
                }
                var model = part.Index == Chest ? _chest
                    : part.Index == CrystalOutline ? _crystal * Matrix4x4.Scale(new Vector3(1.12f, 1.07f, 1.12f))
                    : _crystal;
                Show(part, around, model);
            }
            if (isOpen && hasCore)
            {
                var c = _crystal.GetColumn(3);
                Glow(ground + new Vector3(c.x, c.y, -c.z), (float)pose.CoreGlow, around);
            }
        }

        // The painted pillar and the depth that hides what passes behind it, wherever the animal has gone.
        private void DrawPillar(Vector3 ground, Bounds around)
        {
            PlacePainting(ground);
            Render(_painting, _paintingMaterial, around);
            foreach (var part in _parts)
            {
                if (part.Index < 0)
                {
                    part.Material.SetVector(s_pillar, ground);
                    Render(part.Mesh, part.Material, around);
                }
            }
        }

        private void Show(in Part part, Bounds around, Matrix4x4 model)
        {
            Place2(part, part.Material, model);
            Render(part.Mesh, part.Material, around);
            if (part.Shadow != null)
            {
                Place2(part, part.Shadow, model);
                Render(part.Mesh, part.Shadow, around);
            }
        }

        private void Place2(in Part part, Material material, Matrix4x4 model)
        {
            if (part.IsTube)
            {
                Place(part, material);
                return;
            }
            material.SetMatrix(s_model, model);
            material.SetMatrix(s_normalModel, model.inverse.transpose);
            material.SetMatrixArray(s_mon, _many);
        }

        private void Glow(Vector3 at, float strength, Bounds around)
        {
            var right = IsoView.Right * GlowRadius;
            var up = IsoView.Up * GlowRadius;
            _glowCorners[0] = at - right - up;
            _glowCorners[1] = at - right + up;
            _glowCorners[2] = at + right + up;
            _glowCorners[3] = at + right - up;
            _glow.SetVertices(_glowCorners);
            _glowMaterial.SetFloat(s_glow, strength);
            Render(_glow, _glowMaterial, around);
        }
    }
}

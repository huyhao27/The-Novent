using System;
using System.IO;
using Novent.Gameplay.Shared.Cameras;
using UnityEngine;
using static Novent.Gameplay.TripViews.BossShape;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Draws Scrapmaw (phase 2 in ScrapmawBody2.cs) from web 164's own meshes (Tools/scrapmaw3d/export.mjs): tubes are bent in the
    /// shader, solid parts follow one matrix each. Nothing is rebuilt or allocated from frame to frame.
    /// </summary>
    public sealed partial class ScrapmawBody : IDisposable
    {
        private const string Folder = "Boss3D/";
        private const float Outline = 0.042f;
        private const float Reach = 40f;
        // After the floor pictures, before anything standing.
        private const int ShadowQueue = 4000;
        // The painting: pixels per u on screen and how far its ground line sits above the lower edge.
        private const float PillarPixelsPerUnit = 135f;
        private const float PillarFoot = 111.7f;
        private const float PillarWidthPixels = 393f;
        private const float PillarHeightPixels = 495f;
        private const float PillarForward = 0.9f;

        private static readonly string[] s_skins = { "da", "vo", "loi", "rang", "khoang", "voTrong", "gan" };
        private static readonly Color32[] s_bases =
        {
            new(0x72, 0x5C, 0x72, 255), new(0xAC, 0x8D, 0x80, 255), new(0xA7, 0x5E, 0x5E, 255), new(0xF2, 0xC6, 0xA3, 255),
            new(0x3A, 0x2F, 0x45, 255), new(0x6E, 0x5E, 0x60, 255), new(0xB9, 0x70, 0x6C, 255)
        };
        private static readonly float[] s_sharpen = { 1f, 1.3f, 1.7f, 1.3f, 1f, 1f, 1f };

        private static readonly int s_pillar = Shader.PropertyToID("_Pillar");
        private static readonly int s_hong = Shader.PropertyToID("_Hong");
        private static readonly int s_hongDir = Shader.PropertyToID("_HongDir");
        private static readonly int s_around = Shader.PropertyToID("_Around");
        private static readonly int s_teethBig = Shader.PropertyToID("_TeethBig");
        private static readonly int s_teethSmall = Shader.PropertyToID("_TeethSmall");
        private static readonly int s_white = Shader.PropertyToID("_White");
        private static readonly int s_model = Shader.PropertyToID("_Model");
        private static readonly int s_normalModel = Shader.PropertyToID("_NormalModel");
        private static readonly int s_h = Shader.PropertyToID("_H");
        private static readonly int s_d = Shader.PropertyToID("_D");
        private static readonly int s_u = Shader.PropertyToID("_U");
        private static readonly int s_l = Shader.PropertyToID("_L");

        private struct Part
        {
            public Mesh Mesh;
            public Material Material;

            /// <summary>Null for the pillar, which casts none.</summary>
            public Material Shadow;
            public bool IsTube;

            /// <summary>
            /// Tube: body, N, S, E, claw, phase 2 claws C1 to C3. Solid: mouth, head, claw hand, three fingers,
            /// chest, crystal, crystal outline; -1 the pillar.
            /// </summary>
            public int Index;

            /// <summary>The back of the shell doors, drawn only while they are open.</summary>
            public bool IsInside;

            /// <summary>The skin itself, not the plates and spots laid on it.</summary>
            public bool IsSkin;
        }

        private readonly BossFrame _frame = new();
        private readonly Part[] _parts;
        private readonly Mesh _painting;
        private readonly Material _paintingMaterial;
        private readonly Vector4[][] _h = new Vector4[Tubes][], _d = new Vector4[Tubes][], _u = new Vector4[Tubes][], _l = new Vector4[Tubes][];
        private readonly Vector4[] _around = new Vector4[BossFrame.Spheres];
        private readonly Matrix4x4[] _solids = new Matrix4x4[6];

        /// <summary>Flash of each group: lower body, tail, head, plates, N, S, E, claw, core.</summary>
        public readonly float[] White = new float[9];

        private ScrapmawBody(byte[] data, byte[] second, Shader skin, Shader pillar, Shader core, Texture2D[] skins, Texture2D painting)
        {
            for (var i = 0; i < Tubes; i++)
            {
                _h[i] = new Vector4[64];
                _d[i] = new Vector4[64];
                _u[i] = new Vector4[64];
                _l[i] = new Vector4[64];
            }
            _parts = ReadParts(data, skin, pillar, core, skins);
            _second = ReadParts(second, skin, pillar, core, skins);
            _coreSkin = core;
            InitSecond();

            _painting = new Mesh { name = "ScrapmawPillar" };
            _painting.MarkDynamic();
            _painting.SetVertices(new Vector3[4]);
            _painting.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            _painting.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            _paintingMaterial = new Material(pillar) { renderQueue = 2400 };
            _paintingMaterial.SetTexture("_BaseMap", painting);
            _paintingMaterial.SetShaderPassEnabled("UniversalForward", false);
        }

        private static Part[] ReadParts(byte[] data, Shader skin, Shader pillar, Shader core, Texture2D[] skins)
        {
            using var reader = new BinaryReader(new MemoryStream(data));
            var parts = new Part[reader.ReadInt32()];
            var rings = new[] { BodyRings, ArmRings, ArmRings, ArmRings, ClawRings, ClawTubeRings, ClawTubeRings, ClawTubeRings };
            for (var i = 0; i < parts.Length; i++)
            {
                var kind = reader.ReadInt32();
                var index = reader.ReadInt32();
                var picture = reader.ReadInt32();
                var hasOutline = reader.ReadInt32() == 1;
                var flags = reader.ReadInt32();
                var mesh = ReadMesh(reader);
                var isCrystal = kind == 1 && index >= Crystal;
                var material = new Material(kind == 2 ? pillar : isCrystal ? core : skin);
                if (kind == 2)
                {
                    material.SetShaderPassEnabled("SRPDefaultUnlit", false);
                    material.renderQueue = 2401;
                }
                else if (isCrystal)
                {
                    // After the glow laid over the body, so the stone itself stays crisp.
                    material.renderQueue = 2404;
                    material.SetShaderPassEnabled(index == Crystal ? "SRPDefaultUnlit" : "UniversalForward", false);
                    material.SetShaderPassEnabled("UniversalForwardOnly", false);
                }
                else
                {
                    material.renderQueue = 2402;
                    material.SetFloat("_IsTube", kind == 0 ? 1f : 0f);
                    material.SetFloat("_Count", kind == 0 ? rings[index] : 0f);
                    material.SetFloat("_Upright", kind == 0 && index == 0 ? 1f : 0f);
                    material.SetFloat("_AlongTube", (flags & 1) != 0 ? 1f : 0f);
                    material.SetFloat("_Net", hasOutline ? Outline : 0f);
                    material.SetFloat("_HasSkin", picture >= 0 ? 1f : 0f);
                    if (picture >= 0)
                    {
                        material.SetTexture("_Skin", skins[picture]);
                        material.SetVector("_SkinBase", (Vector4)(Color)s_bases[picture]);
                        material.SetFloat("_Sharpen", s_sharpen[picture]);
                    }
                }
                Material shadow = null;
                if (kind != 2 && !isCrystal)
                {
                    shadow = new Material(material) { renderQueue = ShadowQueue };
                    shadow.SetShaderPassEnabled("UniversalForward", false);
                    shadow.SetShaderPassEnabled("SRPDefaultUnlit", false);
                    material.SetShaderPassEnabled("UniversalForwardOnly", false);
                    if ((flags & 2) != 0)
                    {
                        ScrapmawBody.Drop(shadow);
                        shadow = null;
                    }
                }
                parts[i] = new Part
                {
                    Mesh = mesh, Material = material, Shadow = shadow, IsTube = kind == 0, Index = index,
                    IsInside = picture == Inside, IsSkin = (flags & 1) != 0
                };
            }
            return parts;
        }

        /// <summary>Null when a file is missing; the painted 2D boss is then drawn instead.</summary>
        public static ScrapmawBody Load()
        {
            var data = Resources.Load<TextAsset>(Folder + "ScrapmawPhase1");
            var skin = Resources.Load<Shader>(Folder + "Scrapmaw");
            var pillar = Resources.Load<Shader>(Folder + "ScrapmawPillar");
            var painting = Resources.Load<Texture2D>(Folder + "ScrapmawPillar");
            var skins = Array.ConvertAll(s_skins, name => Resources.Load<Texture2D>(Folder + "ScrapmawSkin_" + name));
            var second = Resources.Load<TextAsset>(Folder + "ScrapmawPhase2");
            var core = Resources.Load<Shader>(Folder + "ScrapmawCore");
            return data == null || second == null || skin == null || pillar == null || core == null || painting == null ||
                Array.Exists(skins, s => s == null)
                ? null
                : new ScrapmawBody(data.bytes, second.bytes, skin, pillar, core, skins, painting);
        }

        // Web triangles are counter-clockwise from the front, Unity's clockwise: the order is turned round.
        private static Mesh ReadMesh(BinaryReader reader)
        {
            const int stride = 23;
            var count = reader.ReadInt32();
            var indexCount = reader.ReadInt32();
            var positions = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var extra = new Vector4[count];
            var tooth = new Vector4[count];
            var more = new Vector4[count];
            var colours = new Color[count];
            var v = new float[stride];
            for (var i = 0; i < count; i++)
            {
                for (var c = 0; c < stride; c++)
                {
                    v[c] = reader.ReadSingle();
                }
                positions[i] = new Vector3(v[0], v[1], v[2]);
                normals[i] = new Vector3(v[3], v[4], v[5]);
                uv[i] = new Vector2(v[6], v[7]);
                extra[i] = new Vector4(v[8], v[9], v[10], v[11]);
                tooth[i] = new Vector4(v[12], v[13], v[14], v[15]);
                more[i] = new Vector4(v[16], v[17], v[18], v[19]);
                colours[i] = new Color(v[20], v[21], v[22], 1f);
            }
            var triangles = new int[indexCount];
            for (var i = 0; i < indexCount; i += 3)
            {
                triangles[i] = reader.ReadInt32();
                triangles[i + 2] = reader.ReadInt32();
                triangles[i + 1] = reader.ReadInt32();
            }
            var mesh = new Mesh { name = "Scrapmaw" };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, extra);
            mesh.SetUVs(2, tooth);
            mesh.SetUVs(3, more);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private static void Copy(float[] from, Vector4[] to, int count)
        {
            for (var i = 0; i < count; i++)
            {
                to[i] = new Vector4(from[i * 4], from[i * 4 + 1], from[i * 4 + 2], from[i * 4 + 3]);
            }
        }

        private void Fill(int slot, BossTube tube)
        {
            Copy(tube.H, _h[slot], tube.Count);
            Copy(tube.D, _d[slot], tube.Count);
            Copy(tube.U, _u[slot], tube.Count);
            Copy(tube.L, _l[slot], tube.Count);
        }

        private static Matrix4x4 Turn(double radians, Vector3 axis)
        {
            return Matrix4x4.Rotate(Quaternion.AngleAxis((float)(radians * (180 / Math.PI)), axis));
        }

        /// <summary>Matrices of the solid parts in the web's space: mouth, head, claw hand, three fingers.</summary>
        public static void Solids(BossFrame f, BossPose pose, Matrix4x4[] into)
        {
            var head = Matrix4x4.Translate(new Vector3((float)f.HeadX, (float)f.HeadY, (float)f.HeadZ))
                * Turn(f.HeadTurn, Vector3.up) * Matrix4x4.Scale(Vector3.one * (float)NO);
            into[1] = head;
            into[0] = head * Matrix4x4.Translate(new Vector3((float)DauX, (float)DauY, (float)-DauZ))
                * Turn(f.MouthTurn, Vector3.up) * Turn(f.MouthPitch, Vector3.right)
                * Matrix4x4.Scale(new Vector3((float)f.MouthOpenX, (float)f.MouthOpenY, 1f));
            if (!pose.HasClaw)
            {
                return;
            }
            var tip = pose.Claw[ClawRings - 1];
            var aim = new Vector3((float)pose.ClawAim.X, (float)pose.ClawAim.Y, (float)-pose.ClawAim.Z);
            var hand = Matrix4x4.Translate(new Vector3((float)tip.X, (float)tip.Y, (float)-tip.Z))
                * (aim.sqrMagnitude > 1e-10f ? Matrix4x4.Rotate(Quaternion.LookRotation(aim, Vector3.up)) : Matrix4x4.identity);
            into[2] = hand;
            var bend = 0.12 * pose.ClawClosed - 0.5 * (1 - pose.ClawClosed);
            for (var i = 0; i < 3; i++)
            {
                into[3 + i] = hand * Turn(i * 120 * Rad, Vector3.forward)
                    * Matrix4x4.Translate(new Vector3(0f, 0.2f, 0.12f)) * Turn(bend, Vector3.right);
            }
        }

        private void PlacePainting(Vector3 ground)
        {
            var foot = IsoView.PushBack(ground, -PillarForward) - IsoView.Up * (PillarFoot / PillarPixelsPerUnit);
            var half = IsoView.Right * (PillarWidthPixels / PillarPixelsPerUnit / 2f);
            var up = IsoView.Up * (PillarHeightPixels / PillarPixelsPerUnit);
            s_quad[0] = foot - half;
            s_quad[1] = foot - half + up;
            s_quad[2] = foot + half + up;
            s_quad[3] = foot + half;
            _painting.SetVertices(s_quad);
        }

        private static readonly Vector3[] s_quad = new Vector3[4];

        public void Draw(BossPose pose, Vector2 pillar)
        {
            _frame.Set(pose);
            var ground = new Vector3(pillar.x, 0f, pillar.y);
            var f = _frame;
            Shader.SetGlobalVector(s_pillar, ground);
            Shader.SetGlobalFloat(s_pha, 0f);
            Shader.SetGlobalFloat(s_pale, 0f);
            Shader.SetGlobalVector(s_thung, new Vector4(0f, 0f, 0f, -1f));
            Shader.SetGlobalVector(s_hong, new Vector4((float)f.HongX, (float)f.HongY, (float)f.HongZ, (float)(DauR * NO)));
            Shader.SetGlobalVector(s_hongDir, new Vector3((float)f.HongDirX, (float)f.HongDirY, (float)f.HongDirZ));
            Copy(f.Around, _around, BossFrame.Spheres);
            Shader.SetGlobalVectorArray(s_around, _around);
            Shader.SetGlobalFloat(s_teethBig, (float)f.TeethBig);
            Shader.SetGlobalFloat(s_teethSmall, (float)f.TeethSmall);
            Shader.SetGlobalFloatArray(s_white, White);

            Fill(0, f.Body);
            for (var a = 0; a < 3; a++)
            {
                Fill(1 + a, f.Arms[a]);
            }
            if (pose.HasClaw)
            {
                Fill(4, f.Claw);
            }
            Solids(_frame, pose, _solids);
            PlacePainting(ground);

            var around = new Bounds(ground, Vector3.one * Reach);
            Render(_painting, _paintingMaterial, around);
            foreach (var part in _parts)
            {
                if (part.Index < 0)
                {
                    part.Material.SetVector(s_pillar, ground);
                }
                var isClaw = part.IsTube ? part.Index == 4 : part.Index >= 2;
                if (isClaw && !pose.HasClaw)
                {
                    continue;
                }
                Place(part, part.Material);
                Render(part.Mesh, part.Material, around);
                if (part.Shadow != null)
                {
                    Place(part, part.Shadow);
                    Render(part.Mesh, part.Shadow, around);
                }
            }
        }

        private void Place(in Part part, Material material)
        {
            if (part.IsTube)
            {
                material.SetVectorArray(s_h, _h[part.Index]);
                material.SetVectorArray(s_d, _d[part.Index]);
                material.SetVectorArray(s_u, _u[part.Index]);
                material.SetVectorArray(s_l, _l[part.Index]);
            }
            else if (part.Index >= 0)
            {
                material.SetMatrix(s_model, _solids[part.Index]);
                material.SetMatrix(s_normalModel, _solids[part.Index].inverse.transpose);
            }
        }

        private static void Render(Mesh mesh, Material material, Bounds bounds)
        {
            var settings = new RenderParams(material) { worldBounds = bounds };
            Graphics.RenderMesh(settings, mesh, 0, Matrix4x4.identity);
        }

        // Tests load the meshes outside Play Mode, where Destroy is refused.
        internal static void Drop(UnityEngine.Object item)
        {
            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(item);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(item);
            }
        }

        public void Dispose()
        {
            DisposeSecond();
            foreach (var part in _parts)
            {
                ScrapmawBody.Drop(part.Mesh);
                ScrapmawBody.Drop(part.Material);
                ScrapmawBody.Drop(part.Shadow);
            }
            ScrapmawBody.Drop(_painting);
            ScrapmawBody.Drop(_paintingMaterial);
        }
    }
}

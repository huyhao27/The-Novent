using System;
using static Novent.Gameplay.TripViews.BossShape;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// What a tube's shader reads, one ring per vec4, three.js axes (z is minus the game's). H centre and radius,
    /// D direction and flare, U bend and distance along, L the ring's up. Port of taoOng.dat in web 164 khoi.mjs.
    /// </summary>
    public sealed class BossTube
    {
        public readonly int Count;
        public readonly float[] H, D, U, L;
        private readonly double[] _h, _d, _s;

        public BossTube(int count)
        {
            Count = count;
            H = new float[count * 4];
            D = new float[count * 4];
            U = new float[count * 4];
            L = new float[count * 4];
            _h = new double[count * 4];
            _d = new double[count * 4];
            _s = new double[count];
        }

        /// <param name="isUpright">The body keeps the sky as up; arms carry it along so they can stand.</param>
        /// <param name="back">Phase 2 body: the way of the back ridge at each ring, web axes.</param>
        public void Set(P4[] rings, bool isUpright = false, P4[] back = null)
        {
            var n = Count;
            double s = 0;
            for (var i = 0; i < n; i++)
            {
                var o = i * 4;
                _h[o] = rings[i].X;
                _h[o + 1] = rings[i].Y;
                _h[o + 2] = -rings[i].Z;
                _h[o + 3] = rings[i].W;
                if (i > 0)
                {
                    var x = _h[o] - _h[o - 4];
                    var y = _h[o + 1] - _h[o - 3];
                    var z = _h[o + 2] - _h[o - 2];
                    s += Math.Sqrt(x * x + y * y + z * z);
                }
                _s[i] = s;
            }
            for (var i = 0; i < n; i++)
            {
                var o = i * 4;
                var a = Math.Max(0, i - 1);
                var b = Math.Min(n - 1, i + 1);
                var da = Math.Max(1e-5, _s[i] - _s[a]);
                var db = Math.Max(1e-5, _s[b] - _s[i]);
                var ka = i == 0 ? 0 : i == n - 1 ? 1 : db / (da + db);
                var kb = i == 0 ? 1 : i == n - 1 ? 0 : da / (da + db);
                double length = 0;
                for (var c = 0; c < 3; c++)
                {
                    var v = (_h[o + c] - _h[a * 4 + c]) / da * ka + (_h[b * 4 + c] - _h[o + c]) / db * kb;
                    _d[o + c] = v;
                    length += v * v;
                }
                length = Math.Sqrt(length);
                if (length == 0)
                {
                    length = 1;
                }
                for (var c = 0; c < 3; c++)
                {
                    _d[o + c] /= length;
                }
                _d[o + 3] = (_h[b * 4 + 3] - _h[a * 4 + 3]) / Math.Max(0.05, _s[b] - _s[a]);
            }
            double ux = 0, uy = 1, uz = 0;
            for (var i = 0; i < n; i++)
            {
                var o = i * 4;
                var a = i;
                var b = i;
                while (a > 0 && _s[i] - _s[a] < 0.45)
                {
                    a--;
                }
                while (b < n - 1 && _s[b] - _s[i] < 0.45)
                {
                    b++;
                }
                var l = Math.Max(0.05, _s[b] - _s[a]);
                for (var c = 0; c < 3; c++)
                {
                    U[o + c] = (float)((_d[b * 4 + c] - _d[a * 4 + c]) / l);
                }
                U[o + 3] = (float)_s[i];
                for (var c = 0; c < 4; c++)
                {
                    H[o + c] = (float)_h[o + c];
                    D[o + c] = (float)_d[o + c];
                }
                if (!isUpright)
                {
                    // Slide the up vector along the tube without twisting.
                    var dot = ux * _d[o] + uy * _d[o + 1] + uz * _d[o + 2];
                    ux -= dot * _d[o];
                    uy -= dot * _d[o + 1];
                    uz -= dot * _d[o + 2];
                    var len = Math.Sqrt(ux * ux + uy * uy + uz * uz);
                    if (len == 0)
                    {
                        len = 1;
                    }
                    ux /= len;
                    uy /= len;
                    uz /= len;
                }
                L[o] = back == null ? (float)ux : (float)back[i].X;
                L[o + 1] = back == null ? (float)uy : (float)back[i].Y;
                L[o + 2] = back == null ? (float)uz : (float)-back[i].Z;
            }
        }
    }

    /// <summary>
    /// The frame's tubes and head from a pose: datThan, chumCo and the head group of web 164 khoi.mjs.
    /// </summary>
    public sealed class BossFrame
    {
        public const int Spheres = 20;

        public readonly BossTube Body = new(BodyRings);
        public readonly BossTube[] Arms = { new(ArmRings), new(ArmRings), new(ArmRings) };
        public readonly BossTube Claw = new(ClawRings);

        /// <summary>Balls along the body for the dark gaps of the other tubes.</summary>
        public readonly float[] Around = new float[Spheres * 4];

        // three.js space: head group position and turn, mouth turn and stretch, mouth centre and view.
        public double HeadX, HeadY, HeadZ, HeadTurn;
        public double MouthPitch, MouthTurn, MouthOpenX, MouthOpenY;
        public double HongX, HongY, HongZ, HongDirX, HongDirY, HongDirZ;
        public double TeethBig, TeethSmall;

        public void Set(BossPose pose)
        {
            var hang = pose.Body;
            var body = pose.Pose;
            var mouth = Bien(body, DauX0, DauY0, DauZ0, 1, 1, 1);
            var pitch = DauNgua - pose.Cui;
            var hx = Math.Cos(pose.Mat) * Math.Cos(pitch);
            var hy = Math.Sin(pitch);
            var hz = Math.Sin(pose.Mat) * Math.Cos(pitch);
            const double from = 0.86;
            const double back = 0.5 * NO;
            for (var i = 0; i < BodyRings; i++)
            {
                var v = BodyPlaces[i];
                if (v <= from)
                {
                    continue;
                }
                var w = Mem((v - from) / (1 - from));
                var lui = back + (1 - v) * BodyLength;
                var q = hang[i];
                q.X += (mouth.X - hx * lui - q.X) * w;
                q.Y += (mouth.Y - hy * lui - q.Y) * w;
                q.Z += (mouth.Z - hz * lui - q.Z) * w;
                hang[i] = q;
            }
            HongX = mouth.X;
            HongY = mouth.Y;
            HongZ = -mouth.Z;
            HongDirX = hx;
            HongDirY = hy;
            HongDirZ = -hz;

            Body.Set(hang, true);
            var step = (BodyRings - 4) / (double)(Spheres - 1);
            for (var i = 0; i < Spheres; i++)
            {
                var q = hang[3 + (int)Math.Floor(i * step + 0.5)];
                Around[i * 4] = (float)q.X;
                Around[i * 4 + 1] = (float)q.Y;
                Around[i * 4 + 2] = (float)-q.Z;
                Around[i * 4 + 3] = (float)q.W;
            }
            for (var a = 0; a < 3; a++)
            {
                Arms[a].Set(pose.Arms[a]);
            }
            if (pose.HasClaw)
            {
                Claw.Set(pose.Claw);
            }

            // The head turns about the pillar like the neck, then shifts with the body's lean and rise.
            var moved = Bien(body, DauX0, DauY0, DauZ0, 1, 1, 1);
            var still = Bien(new BossBody { GDau = body.GDau, GDuoi = body.GDau }, DauX0, DauY0, DauZ0, 1, 1, 1);
            var c = Math.Cos(body.Van);
            var s = Math.Sin(body.Van);
            HeadTurn = body.GDau + body.Van;
            HeadX = moved.X - (still.X * c - still.Z * s);
            HeadY = moved.Y - still.Y;
            HeadZ = -(moved.Z - (still.X * s + still.Z * c));
            MouthPitch = -DauNgua + pose.Cui;
            MouthTurn = Goc(pose.Mat + Math.PI / 2 - HeadTurn);
            var open = pose.Ham > 1 ? pose.Ham : 0.6 + 0.4 * pose.Ham;
            MouthOpenX = open;
            MouthOpenY = open;
            var beat = body.Tho.HasValue ? 0.05 * NhipTho(body.Tho.Value - 0.35) : 0;
            TeethBig = pose.Xoe + beat;
            TeethSmall = pose.Xoe * 0.6 + beat;
        }

        private static double DauX0 => BossShape.DauX * NO;
        private static double DauY0 => BossShape.DauY * NO;
        private static double DauZ0 => BossShape.DauZ * NO;
    }
}

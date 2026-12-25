using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Light one can see in the air: a cone from the main lamp of a room, slanted bands of sun outside.</summary>
    public sealed class DustBeams
    {
        private const int Motes = 14;
        private const float MoteSize = 0.035f;

        // In the air before everything that stands there.
        private const float NearCamera = -12f;

        // As if this many ever narrower beams lay over each other: brightest in the middle.
        private static readonly float[] s_widths = { 1.3f, 1.15f, 1f, 0.85f, 0.7f, 0.55f, 0.4f, 0.25f };
        private static readonly Vector2[] s_lampFade = { new(0f, 0.12f), new(0.4f, 0.07f), new(1f, 0f) };
        private static readonly Vector2[] s_sunFade = { new(0f, 0f), new(0.45f, 0.06f), new(0.85f, 0.05f), new(1f, 0f) };
        // Aside, along, width: three bands around the landing, u.
        private static readonly Vector3[] s_sunBands = { new(-4.6f, 1f, 0.9f), new(-0.8f, -0.6f, 1.4f), new(3.4f, 1.6f, 0.8f) };

        private readonly LightSettings _settings;

        public DustBeams(LightSettings settings)
        {
            _settings = settings;
        }

        public void Sun(ShapeBatch batch, Vector2 center, Vector2 way, float strength, float time)
        {
            const float Run = 5f;
            const float Rise = 6.5f;
            var side = new Vector2(-way.y, way.x);
            for (var i = 0; i < s_sunBands.Length; i++)
            {
                var band = s_sunBands[i];
                var foot = center + side * band.x + way * band.y;
                Draw(batch, new Beam
                {
                    From = (foot - way * Run).ToWorld(Rise), To = foot.ToWorld(), Side = side.ToWorld(), FromWidth = band.z * 0.8f,
                    ToWidth = band.z, Color = _settings.SunColor, Strength = strength, Share = 1f, Index = i
                }, s_sunFade, time);
            }
        }

        public void Lamp(ShapeBatch batch, LightSourceDef lamp, Vector2 roomMiddle, float level, float strength, float time)
        {
            const float Reach = 0.8f;
            var way = (roomMiddle - lamp.Position).normalized;
            Draw(batch, new Beam
            {
                From = lamp.Position.ToWorld(lamp.Height + 0.5f), To = (lamp.Position + way * (lamp.Radius * Reach)).ToWorld(),
                Side = new Vector2(-way.y, way.x).ToWorld(), FromWidth = 0.25f, ToWidth = 1.9f, Color = lamp.Color, Strength = strength,
                Share = level
            }, s_lampFade, time);
        }

        private static void Draw(ShapeBatch batch, in Beam beam, Vector2[] fade, float time)
        {
            var columns = s_widths.Length * 2;
            var first = batch.Vertices.Count;
            foreach (var stop in fade)
            {
                for (var i = 0; i < columns; i++)
                {
                    var isLeft = i < s_widths.Length;
                    var layers = isLeft ? i : columns - 1 - i;
                    var aside = s_widths[layers] * (isLeft ? -1f : 1f);
                    var alpha = 1f - Mathf.Pow(1f - stop.y * beam.Share, layers);
                    batch.AddPoint(beam.At(stop.x, aside), AddedLight.Screen(beam.Color, alpha * beam.Strength));
                }
            }

            batch.AddGridTriangles(first, columns - 1, fade.Length - 1);
            for (var i = 0; i < Motes; i++)
            {
                var a = Mathf.Repeat(i * 0.618f + beam.Index * 0.31f, 1f);
                var b = Mathf.Repeat(i * 0.377f + beam.Index * 0.17f, 1f);
                var along = Mathf.Repeat(a + time * (0.008f + 0.008f * b), 1f);
                var alpha = 0.75f * Mathf.Sin(along * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(time * 0.7f + i * 2f)) * beam.Strength;
                batch.AddSquare(beam.At(along, 0.8f * Mathf.Sin(b * 6.28f + time * 0.13f)), MoteSize, AddedLight.Screen(beam.Color, alpha));
            }
        }

        private struct Beam
        {
            public Vector3 From;
            public Vector3 To;
            public Vector3 Side;
            public float FromWidth;
            public float ToWidth;
            public Color Color;
            public float Strength;

            /// <summary>How brightly the lamp burns right now, 0–1.</summary>
            public float Share;

            public int Index;

            public Vector3 At(float along, float aside)
            {
                return IsoView.PushBack(Vector3.Lerp(From, To, along) + Side * (aside * Mathf.Lerp(FromWidth, ToWidth, along)), NearCamera);
            }
        }
    }
}

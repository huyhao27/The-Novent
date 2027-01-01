using System;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The capture ring and its four claws in the art of web 164 (render/bat.mjs, veAnh).</summary>
    public sealed class CaptureRing : IDisposable
    {
        public enum Kind
        {
            Holding,
            Slipping,
            Leaving
        }

        /// <summary>Share of the grace left under which the catch is about to get away.</summary>
        public const float LeavingAt = 0.4f;

        private const float EscapeSeconds = 1f;
        private const float HalfCanvasHeight = 540f;
        private const int Shards = 8;

        private readonly TripViewKit _kit;
        private readonly PictureMesh _base;
        private readonly PictureMesh _fill;
        private readonly PictureMesh _claws;

        public CaptureRing(TripViewKit kit)
        {
            _kit = kit;
            _base = new PictureMesh("Capture Ring Base", kit.Root, DrawOrder.Actors + 2, true);
            _fill = new PictureMesh("Capture Ring", kit.Root, DrawOrder.Actors + 3, true);
            _claws = new PictureMesh("Capture Claws", kit.Root, DrawOrder.Actors + 4, true);
        }

        public static Kind KindOf(bool isSlipping, float grace)
        {
            return !isSlipping ? Kind.Holding : grace < LeavingAt ? Kind.Leaving : Kind.Slipping;
        }

        // Web px of the 1080 high picture, in u.
        private float Pixel => _kit.Game.Camera.HalfView.y / HalfCanvasHeight;

        private float RadiusAround(float creatureRadius)
        {
            return Mathf.Clamp(creatureRadius + 16f * Pixel, 48f * Pixel, 110f * Pixel);
        }

        public void Hide()
        {
            _base.Clear();
            _fill.Clear();
            _claws.Clear();
        }

        /// <summary>False without all the pictures; the caller then draws lines.</summary>
        public bool Draw(Kind kind, Vector3 center, float creatureRadius, float progress, float time)
        {
            var state = kind == Kind.Holding ? "Normal" : kind == Kind.Slipping ? "OffTarget" : "Escaping";
            if (!TryGet("UI_Capture_Ring_Base", out var empty) || !TryGet("UI_Capture_Ring_" + state, out var ring)
                || !TryGet("UI_Capture_Claw_" + state, out var claw))
            {
                return false;
            }

            // Drops the pieces of a catch that just got away.
            Hide();
            var pixel = Pixel;
            var isCalm = _kit.Comfort.IsMotionReduced;
            var radius = RadiusAround(creatureRadius);
            if (kind == Kind.Slipping && !isCalm)
            {
                center += IsoView.Right * (Mathf.Sin(time * 42f) * 6f * pixel);
            }
            var size = kind == Kind.Leaving ? radius * 0.8f : radius;
            var alpha = kind != Kind.Leaving || isCalm || time * 2.5f % 1f < 0.6f ? 1f : 0.35f;
            var right = IsoView.Right * (size * 1.3f);
            var up = IsoView.Up * (size * 1.3f);
            _base.AddQuad(center, right, up);
            _base.Show(empty, alpha);
            _fill.AddWedge(center, right, up, 0f, Mathf.Clamp01(progress));
            _fill.Show(ring, alpha);

            var gap = kind == Kind.Holding ? 20f + 14f * (1f - Mathf.Clamp01(progress)) : kind == Kind.Slipping ? 40f : 26f;
            var reach = size + gap * pixel;
            // The claw is drawn 72 px wide from 30 px outside its corner; leaving, it turns round the corner.
            var flip = kind == Kind.Leaving ? -1f : 1f;
            for (var quarter = 0; quarter < 4; quarter++)
            {
                var turn = Quaternion.AngleAxis(quarter * 90f, IsoView.Forward);
                var x = turn * IsoView.Right;
                var y = turn * IsoView.Up;
                var corner = center - x * reach + y * reach;
                _claws.AddQuad(corner + (x - y) * (6f * pixel * flip), x * (36f * pixel * flip), y * (36f * pixel * flip));
            }
            _claws.Show(claw, alpha);
            return true;
        }

        /// <summary>The ring flying apart in eight pieces; false once it is over or without the picture.</summary>
        public bool DrawEscaped(Vector3 center, float creatureRadius, float age)
        {
            if (age >= EscapeSeconds || !TryGet("UI_Capture_Ring_Normal", out var ring))
            {
                return false;
            }

            var radius = RadiusAround(creatureRadius);
            var far = age * 45f * Pixel;
            for (var i = 0; i < Shards; i++)
            {
                var from = (float)i / Shards + 0.2f / (2f * Mathf.PI);
                var middle = (from * 2f * Mathf.PI) + 0.2f;
                // Angles of the web build run clockwise from the right, shares here from the top.
                var offset = (IsoView.Right * Mathf.Cos(middle) - IsoView.Up * Mathf.Sin(middle)) * far;
                var share = from + 0.25f;
                _fill.AddWedge(center + offset, IsoView.Right * (radius * 1.3f), IsoView.Up * (radius * 1.3f), share,
                    share + 0.45f / (2f * Mathf.PI));
            }
            _fill.Show(ring, 1f - age / EscapeSeconds);
            return true;
        }

        public void Dispose()
        {
            _base.Dispose();
            _fill.Dispose();
            _claws.Dispose();
        }

        private bool TryGet(string id, out Sprite sprite)
        {
            sprite = _kit.TryGetArt(id, VisualStates.Default, out var entry) ? entry.Sprite : null;
            return sprite != null;
        }
    }
}

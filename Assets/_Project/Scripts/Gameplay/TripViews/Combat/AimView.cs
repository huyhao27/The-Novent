using Novent.Core;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>GD-209: local weapon ink and four corners, in web 164's 1920 x 1080 drawing units.</summary>
    public sealed class AimView : TripView
    {
        private const float HalfCanvasHeight = 540f;
        private const float AimHeight = 0.55f;
        private const float StartDistance = 0.7f;
        private static readonly Color s_ink = new Color32(0x0C, 0x0F, 0x2C, 255);
        private static readonly Color s_amber = new Color32(0xF2, 0x6B, 0x1D, 255);
        private static readonly Color s_muted = new Color32(0xAA, 0xB6, 0xDC, 255);

        private readonly ShapeBatch _ink = new();
        private readonly ShapeBatchRenderer _renderer;
        private readonly IWorldLabel _label;

        public AimView(TripViewKit kit)
            : base(kit)
        {
            _ink.Vertices.Capacity = _ink.Colors.Capacity = 256;
            _ink.Triangles.Capacity = 1024;
            _renderer = new ShapeBatchRenderer(kit.Root, kit.ShapeShader, "Local Aim Guide", DrawOrder.Top);
            if (Services.TryGet<IWorldMarkers>(out var markers))
            {
                _label = markers.CreateLabel(kit.Root, 30f / 108f);
                _label.SetColor(new Color32(0xEA, 0xF1, 0xFF, 255));
                _label.SetVisible(false);
            }
        }

        public override void Refresh(in TripFrame frame)
        {
            _ink.Clear();
            var belt = Kit.Game.Gear.Belt;
            if (belt == null || Kit.Game.Flyers.Local == null || Kit.Game.Simulation.IsPaused
                || Kit.Game.Input?.Context != InputContext.Flight || Kit.Game.Film?.IsPlaying == true || TripCut.Playing != null)
            {
                Hide();
                return;
            }

            var guide = belt.Guide;
            var pixel = Kit.Game.Camera.HalfView.y / HalfCanvasHeight;
            var isHit = guide.Kind == AimGuideKind.Hit;
            if (guide.IsStick)
            {
                DrawRay(guide, pixel, isHit);
            }

            if (isHit || guide.Kind == AimGuideKind.OutOfRange)
            {
                var color = isHit ? s_amber : s_muted;
                var ink = s_ink;
                if (isHit && belt.CooldownRatio > 0f)
                {
                    color.a = ink.a = 0.45f;
                }
                DrawCorners(guide.Target.ToWorld(AimHeight), Mathf.Max(26f * pixel, guide.Radius) + 14f * pixel,
                    pixel, color, ink);
            }

            DrawLabel(guide, pixel);
            _renderer.Upload(_ink, frame.Window.Focus);
        }

        private void DrawRay(in AimGuide guide, float pixel, bool isHit)
        {
            var start = (guide.Origin + guide.Direction * StartDistance).ToWorld(AimHeight);
            var end = (guide.Origin + guide.Direction * Mathf.Max(StartDistance, guide.Length)).ToWorld(AimHeight);
            var color = guide.Kind == AimGuideKind.Empty ? s_muted : s_amber;
            var ink = s_ink;
            color.a = ink.a = isHit ? 1f : 0.55f;
            Stroke(start, end, (isHit ? 11f : 7f) * pixel, 7f * pixel, color, ink);
            if (guide.Kind == AimGuideKind.Miss)
            {
                var direction = IsoView.ToScreen(guide.Direction).normalized;
                var side = (IsoView.Up * direction.x - IsoView.Right * direction.y) * (18f * pixel);
                Stroke(end - side, end + side, 5f * pixel, 7f * pixel, color, ink);
            }
            else if (guide.Kind == AimGuideKind.Blocked)
            {
                var right = IsoView.Right * (14f * pixel);
                var up = IsoView.Up * (14f * pixel);
                Stroke(end - right - up, end + right + up, 6f * pixel, 7f * pixel, color, ink);
                Stroke(end - right + up, end + right - up, 6f * pixel, 7f * pixel, color, ink);
            }
        }

        private void Stroke(Vector3 start, Vector3 end, float width, float border, Color color, Color ink)
        {
            _ink.AddTopRoundLine(start, end, width + border, ink);
            _ink.AddTopRoundLine(start, end, width, color);
        }

        private void DrawCorners(Vector3 center, float radius, float pixel, Color color, Color ink)
        {
            for (var pass = 0; pass < 2; pass++)
            {
                var width = (pass == 0 ? 15f : 8f) * pixel;
                var tint = pass == 0 ? ink : color;
                for (var x = -1; x <= 1; x += 2)
                {
                    for (var y = -1; y <= 1; y += 2)
                    {
                        var right = IsoView.Right * x;
                        var up = IsoView.Up * y;
                        var corner = center + (right + up) * radius;
                        _ink.AddTopLine(corner - right * (20f * pixel), corner + right * (width / 2f), width, tint);
                        _ink.AddTopLine(corner, corner - up * (20f * pixel), width, tint);
                    }
                }
            }
        }

        private void DrawLabel(in AimGuide guide, float pixel)
        {
            if (_label == null)
            {
                return;
            }
            var text = guide.Kind == AimGuideKind.Empty ? "gear.no-ammo"
                : guide.Kind == AimGuideKind.OutOfRange ? "gear.too-far" : null;
            _label.SetVisible(text != null);
            if (text != null)
            {
                _label.SetText(Services.Get<IGameText>().Get(text));
                _label.SetPosition(guide.Origin + guide.Direction * Mathf.Min(guide.Length, 2.2f),
                    AimHeight + 30f * pixel / IsoView.Squash);
            }
        }

        protected override void OnLeave()
        {
            Hide();
        }

        private void Hide()
        {
            _ink.Clear();
            _renderer.Upload(_ink, Vector2.zero);
            _label?.SetVisible(false);
        }

        public override void Dispose()
        {
            _label?.Release();
            _renderer.Dispose();
        }
    }
}

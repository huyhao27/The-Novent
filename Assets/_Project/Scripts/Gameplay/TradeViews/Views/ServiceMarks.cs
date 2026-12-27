using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>
    /// What the services show in the room: a sign over the ship that asks, a mark at every leak of its hull,
    /// and the charge at the feet of whoever holds the charger.
    /// </summary>
    public sealed class ServiceMarks
    {
        // Shapes of the signs, x right and y up, 1 = the size of the sign.
        private static readonly Vector2[] s_bolt =
        {
            new(0.25f, 1f), new(-0.65f, -0.15f), new(-0.05f, -0.15f), new(-0.25f, -1f), new(0.65f, 0.2f), new(0.05f, 0.2f)
        };

        private static readonly Vector2[] s_hull =
        {
            new(-0.8f, 0.8f), new(0.8f, 0.8f), new(0.8f, -0.8f), new(-0.8f, -0.8f), new(-0.8f, 0.8f)
        };

        private static readonly Vector2[] s_hullCrack = { new(0.15f, 0.8f), new(-0.2f, 0.25f), new(0.25f, -0.1f), new(-0.1f, -0.45f) };

        private static readonly Vector2[] s_pulse =
        {
            new(-1f, -0.1f), new(-0.55f, -0.1f), new(-0.25f, 0.85f), new(0.15f, -0.85f), new(0.4f, -0.1f), new(1f, -0.1f)
        };

        private static readonly Vector2[] s_crack = { new(0.1f, 0.65f), new(-0.25f, 0.15f), new(0.25f, -0.1f), new(-0.1f, -0.65f) };

        private static readonly Vector2[] s_check = { new(-0.5f, 0f), new(-0.1f, -0.4f), new(0.5f, 0.4f) };

        private readonly ScreenPen _pen = new();
        private readonly Vector2[] _corners = new Vector2[6];
        private readonly PortViewsSettings _settings;
        private readonly IPortLayout _layout;

        public ServiceMarks(PortViewsSettings settings, IPortLayout layout)
        {
            _settings = settings;
            _layout = layout;
        }

        /// <param name="player">Null while nobody walks here on this machine.</param>
        public void Draw(ShapeBatch batch, ITradeDock dock, Vector2 ship, Vector2? player, IInteractions interactions)
        {
            var service = dock.Ship?.Service;
            if (service == null || (service.State != ServiceState.Offered && service.State != ServiceState.Accepted))
            {
                return;
            }
            var isAccepted = service.State == ServiceState.Accepted;
            if (!isAccepted || service.Kind != ServiceKind.Hull)
            {
                DrawSign(batch, ship.ToWorld(_settings.SignHeight), service.Kind);
            }
            for (var i = 0; i < service.Leaks.Count; i++)
            {
                DrawLeak(batch, service.Leaks[i], isAccepted, interactions);
            }
            if (isAccepted && service.Kind == ServiceKind.Recharge && player.HasValue &&
                IsWorkedAt(interactions, _layout.Dock(dock.Index)))
            {
                DrawCharge(batch, player.Value.ToWorld(_settings.ChargeHeight), service);
            }
        }

        private void DrawSign(ShapeBatch batch, Vector3 place, ServiceKind kind)
        {
            var middle = Begin(batch, place);
            Disc(middle, _settings.SignRadius, _settings.Warning);
            var size = _settings.SignRadius * _settings.SignIconShare;
            switch (kind)
            {
                case ServiceKind.Recharge:
                    for (var i = 0; i < s_bolt.Length; i++)
                    {
                        _corners[i] = middle + s_bolt[i] * size;
                    }
                    _pen.Fan(middle, _corners, s_bolt.Length, _settings.Text);
                    break;
                case ServiceKind.Hull:
                    Trace(s_hull, middle, size, _settings.Text);
                    Trace(s_hullCrack, middle, size, _settings.Text);
                    break;
                default:
                    Trace(s_pulse, middle, size, _settings.Text);
                    break;
            }
        }

        private void DrawLeak(ShapeBatch batch, ITradeLeak leak, bool isAccepted, IInteractions interactions)
        {
            var isNear = isAccepted && !leak.IsSealed && IsWorkedAt(interactions, leak.Stand);
            var middle = Begin(batch, leak.Mark.ToWorld(_settings.LeakHeight));
            var radius = isNear ? _settings.LeakRadius.y : _settings.LeakRadius.x;
            Disc(middle, radius, leak.IsSealed ? _settings.Progress : isNear ? _settings.Warning : _settings.Danger);
            Trace(leak.IsSealed ? s_check : s_crack, middle, radius, leak.IsSealed ? _settings.Progress : _settings.Text);
            if (isNear && interactions.Hold is { } hold && hold.Option.Position == leak.Stand)
            {
                const float Top = Mathf.PI * 0.5f;
                var size = new Vector2(_settings.SealRingRadius, _settings.SealRingRadius);
                _pen.Arc(middle, size, 0f, Top, -ScreenPen.FullTurn, _settings.MarkLine * 2f, _settings.MarkBack);
                _pen.Arc(middle, size, 0f, Top, -ScreenPen.FullTurn * Mathf.Clamp01(hold.Progress), _settings.MarkLine * 2f,
                    _settings.Warning);
            }
        }

        private void DrawCharge(ShapeBatch batch, Vector3 place, ITradeService service)
        {
            var middle = Begin(batch, place);
            var bar = _settings.ChargeBar;
            Box(middle, bar + _settings.ChargeMargin * 2f, _settings.MarkBack);
            Box(middle, bar, _settings.Dim);
            var left = middle.x - bar.x * 0.5f;
            var from = left + bar.x * service.ZoneStart;
            var to = left + bar.x * service.ZoneEnd;
            Box(new Vector2((from + to) * 0.5f, middle.y), new Vector2(to - from, bar.y), _settings.Progress);
            var charge = bar.x * Mathf.Clamp01(service.Progress);
            Box(new Vector2(left + charge * 0.5f, middle.y), new Vector2(charge, bar.y * 0.5f), _settings.Warning);
            var tick = new Vector2(_settings.MarkLine, bar.y * 1.6f);
            Box(new Vector2(from, middle.y), tick, _settings.Text);
            Box(new Vector2(to, middle.y), tick, _settings.Text);
        }

        private static bool IsWorkedAt(IInteractions interactions, Vector2 spot)
        {
            var prompts = interactions.Prompts;
            for (var i = 0; i < prompts.Count; i++)
            {
                if (prompts[i].Kind == TradeInteractionKinds.Service && prompts[i].Position == spot)
                {
                    return true;
                }
            }
            return false;
        }

        private Vector2 Begin(ShapeBatch batch, Vector3 place)
        {
            _pen.Begin(batch, place, 1f);
            return ScreenPen.ToScreen(place);
        }

        private void Disc(Vector2 middle, float radius, Color edge)
        {
            _pen.Disc(middle, radius + _settings.MarkLine * 0.5f, edge);
            _pen.Disc(middle, radius - _settings.MarkLine * 0.5f, _settings.MarkBack);
        }

        private void Trace(Vector2[] shape, Vector2 middle, float size, Color color)
        {
            for (var i = 1; i < shape.Length; i++)
            {
                _pen.Line(middle + shape[i - 1] * size, middle + shape[i] * size, _settings.MarkLine, color);
            }
        }

        private void Box(Vector2 middle, Vector2 size, Color color)
        {
            var half = size * 0.5f;
            _pen.Quad(middle - half, middle + new Vector2(-half.x, half.y), middle + half, middle + new Vector2(half.x, -half.y), color);
        }
    }
}

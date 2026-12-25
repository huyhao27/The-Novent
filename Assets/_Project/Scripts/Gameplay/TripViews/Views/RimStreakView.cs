using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Dust in the current round the belt: it flows towards the shore, or the way it carries the player.</summary>
    public sealed class RimStreakView : TripView
    {
        private const float BaseWidth = 0.85f;

        private MapOutline _shore;
        private float _run;

        public RimStreakView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            if (_shore == null)
            {
                return;
            }

            var numbers = Kit.Layers.Streaks;
            var focus = frame.Window.Focus;
            var reach = frame.Window.Reach;
            if (_shore.Contains(focus) && _shore.Nearest(focus.x, focus.y, out _, out _) > reach + numbers.CellSize)
            {
                return;
            }

            var flow = Kit.Comfort.IsMotionReduced ? Vector2.zero : FlowOnPlayer();
            var speed = flow.magnitude;
            _run += speed * frame.DeltaTime;
            var force = numbers.PushSpeed > 0f ? Mathf.Min(1f, speed / numbers.PushSpeed) : 0f;
            // Everything drifting stands still while motion is reduced.
            var time = Kit.Comfort.IsMotionReduced ? 0f : frame.Time;
            var from = Vector2Int.FloorToInt((focus - new Vector2(reach, reach)) / numbers.CellSize);
            var to = Vector2Int.FloorToInt((focus + new Vector2(reach, reach)) / numbers.CellSize);
            for (var x = from.x; x <= to.x; x++)
            {
                for (var y = from.y; y <= to.y; y++)
                {
                    for (var index = 0; index < (force > 0f ? 2 : 1); index++)
                    {
                        Draw(RimStreak.Of(x, y, index, numbers), index, numbers, force > 0f ? flow / speed : Vector2.zero, force, time, frame);
                    }
                }
            }
        }

        protected override void OnEnter()
        {
            _shore = Scene.Id == SceneIds.Belt && Scene.Outline is { Count: > 2 } ? new MapOutline(Scene.Outline) : null;
        }

        protected override void OnLeave()
        {
            _shore = null;
        }

        private void Draw(
            in RimStreak streak, int index, in StreakNumbers numbers, Vector2 flow, float force, float time, in TripFrame frame)
        {
            if (!frame.Window.Contains(streak.Place, numbers.CellSize) || _shore.Contains(streak.Place))
            {
                return;
            }

            var distance = (float)_shore.Nearest(streak.Place.x, streak.Place.y, out var nearX, out var nearZ);
            var settings = Kit.Settings.Ambient;
            if (!streak.IsShown(index, distance, force, numbers, settings.StreakCalmShare))
            {
                return;
            }

            var home = (new Vector2((float)nearX, (float)nearZ) - streak.Place) / distance;
            var way = force > 0f ? flow : home;
            var alpha = streak.At(force > 0f ? _run : time * streak.SpeedOf(numbers), out var along);
            alpha *= RimStreak.ShoreShare(distance - along * Vector2.Dot(way, home));
            if (alpha <= 0f)
            {
                return;
            }

            var head = streak.Place + way * along;
            var color = settings.Streak;
            color.a = settings.StreakAlpha * alpha * Mathf.Min(1f, Kit.Comfort.DustShare);
            var tail = color;
            tail.a = 0f;
            var width = numbers.MaxWidth * Mathf.Lerp(BaseWidth, 1f, force) * (force > 0f ? settings.SweptWidth : 1f);
            Kit.UnderActors.AddLine((head - way * streak.Length).ToWorld(), head.ToWorld(), width / 2f, width, tail, color);
        }

        // The map answers for the push only to the simulation; while it takes the stick away, the way flown is the current.
        private Vector2 FlowOnPlayer()
        {
            var local = Kit.Game.Flyers.Local;
            return local != null && local.State != FlyerState.Dashing && Kit.Game.Map.RimInputFactor < 1f
                ? (local.Position - local.PreviousPosition) / Kit.Game.Simulation.StepSeconds
                : Vector2.zero;
        }
    }
}

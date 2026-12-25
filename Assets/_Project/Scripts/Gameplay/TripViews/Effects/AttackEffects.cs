using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Effects of one attacker, from the warning to the breath after it.</summary>
    public sealed class AttackEffects
    {
        private const int Bolts = 6;
        private const float BoltSpread = 0.7f;
        private const float GatherRadius = 0.45f;
        private const float SweepSeconds = 0.2f;
        private const float GoldenTurn = 2.4f;

        private readonly TripViewKit _kit;
        private readonly Vector2[] _points = new Vector2[OutlineMath.MaxPoints];
        private bool _hadAttack;
        private bool _wasActive;
        private float _activeSeconds;
        private int _strikes;

        public AttackEffects(TripViewKit kit)
        {
            _kit = kit;
        }

        /// <param name="source">Species or boss id.</param>
        /// <param name="body">Middle of the body as drawn.</param>
        /// <param name="breathesOut">Shows the pause after an attack.</param>
        public void Play(string source, AttackView? attack, Vector3 body, float radius, in TripFrame frame, bool breathesOut)
        {
            if (!(attack is { } now))
            {
                if (_hadAttack && breathesOut)
                {
                    _kit.Vfx.Emit(VfxEvents.AttackRecover, source, null, body);
                }

                _hadAttack = false;
                _wasActive = false;
                return;
            }

            _hadAttack = true;
            var result = AttackShapes.ResultOf(now);
            if (now.IsActive)
            {
                Strike(source, result, now, body, radius, frame.DeltaTime);
            }
            else
            {
                Warn(source, result, now, body, radius, frame);
            }

            _wasActive = now.IsActive;
        }

        private void Warn(string source, string result, in AttackView attack, Vector3 body, float radius, in TripFrame frame)
        {
            var args = VfxArgs.Default;
            args.Points = _points;
            args.PointCount = AttackShapes.Warning(_points, attack, radius);
            _kit.Vfx.Sustain(VfxEvents.AttackMark, source, result, body, body, frame.DeltaTime, args);

            // Motes gather from changing sides, slower when motion is reduced.
            var beat = Mathf.Floor(frame.Time * (_kit.Comfort.IsMotionReduced ? 2f : 8f));
            var gather = VfxArgs.Default;
            gather.Strength = 0.4f + 0.6f * attack.Progress;
            _kit.Vfx.Sustain(VfxEvents.AttackTelegraph, source, result,
                body + Around(beat * GoldenTurn, radius + GatherRadius), body, frame.DeltaTime, gather);
        }

        private void Strike(string source, string result, in AttackView attack, Vector3 body, float radius, float deltaTime)
        {
            var ahead = body + attack.Direction.ToWorld();
            if (!_wasActive)
            {
                _activeSeconds = 0f;
                _strikes++;
                var args = VfxArgs.Default;
                args.Scale = AttackShapes.ReachOf(attack);
                _kit.Vfx.Emit(VfxEvents.AttackStrike, source, result, body, ahead, args);
                if (result == AttackShapes.Circle)
                {
                    Discharge(source, result, attack, radius);
                }
            }

            _activeSeconds += deltaTime;
            _kit.Vfx.Sustain(VfxEvents.AttackActive, source, result, body, ahead, deltaTime, VfxArgs.Default);
            if (result == AttackShapes.Cone || result == AttackShapes.ConeShort)
            {
                var sweep = VfxArgs.Default;
                sweep.Points = _points;
                sweep.PointCount = AttackShapes.Sweep(_points, attack, Mathf.Min(1f, _activeSeconds / SweepSeconds));
                sweep.IsTapered = true;
                _kit.Vfx.Sustain(VfxEvents.AttackSlash, source, result, body, body, deltaTime, sweep);
            }
        }

        // Bolts of uneven length out of the body, inside the area that hurts.
        private void Discharge(string source, string result, in AttackView attack, float radius)
        {
            for (var i = 0; i < Bolts; i++)
            {
                var side = StableHash.Share(_strikes, i, 1) - 0.5f;
                var length = StableHash.Share(_strikes, i, 2) - 0.5f;
                var angle = (i + side * BoltSpread) / Bolts * Mathf.PI * 2f;
                var args = VfxArgs.Default;
                args.Branch = i + 1;
                var root = attack.Origin.ToWorld(0.15f);
                _kit.Vfx.Emit(VfxEvents.AttackDischarge, source, result,
                    root + Around(angle, radius * 0.7f),
                    root + Around(angle + length * 0.25f, attack.Radius * (0.78f + length * 0.4f)), args);
            }
        }

        private static Vector3 Around(float angle, float radius)
        {
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }
    }
}

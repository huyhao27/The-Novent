using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Plays an attack from its table row: warning, active part, recovery. Same rules for species and boss.</summary>
    public sealed class AttackRunner
    {
        // Gets on less than this share of a step = it hit something, more = it only grazes along it.
        private const float BlockedShare = 0.5f;

        private readonly FlyerStriker _striker;

        public AttackRunner(FlyerStriker striker)
        {
            _striker = striker;
        }

        /// <summary>Advances a running attack. Returns false on the step it ends; the caller then ends the run.</summary>
        public bool Step(AttackRun run, CreatureBody body, IMapGeometry geometry, IFlyer target, string sourceId, float deltaTime)
        {
            run.Elapsed += deltaTime;
            switch (run.Phase)
            {
                case AttackPhase.Telegraph:
                    Aim(run, body, target, deltaTime);
                    if (StepTimer.HasReached(run.Elapsed, run.TelegraphSeconds))
                    {
                        run.Launch(body.Position);
                    }
                    return true;
                case AttackPhase.Active:
                    if (run.Definition.Type == AttackShapes.Dash)
                    {
                        Rush(run, body, geometry, deltaTime);
                    }
                    _striker.Strike(run, body, geometry, sourceId);
                    if (StepTimer.HasReached(run.Elapsed, run.Definition.ActiveSeconds))
                    {
                        run.EnterPhase(AttackPhase.Recovery);
                        body.Stop();
                    }
                    return true;
                default:
                    return !StepTimer.HasReached(run.Elapsed, run.RecoverySeconds);
            }
        }

        public void Strike(AttackRun run, CreatureBody body, IMapGeometry geometry, string sourceId, float nose)
        {
            _striker.Strike(run, body, geometry, sourceId, nose);
        }

        // The direction keeps following the target until the warning ends, unless the table locks it at the start.
        private static void Aim(AttackRun run, CreatureBody body, IFlyer target, float deltaTime)
        {
            var isFirstStep = run.Elapsed <= deltaTime + StepTimer.Tolerance;
            if (run.HasFixedAim || target == null || (run.Definition.IsTargetLockedAtStart && !isFirstStep))
            {
                return;
            }
            body.TurnTowards(target.Position - body.Position, deltaTime);
            run.Direction = body.Facing;
        }

        private static void Rush(AttackRun run, CreatureBody body, IMapGeometry geometry, float deltaTime)
        {
            var distance = Mathf.Min(run.Definition.MoveSpeed * deltaTime, run.Definition.Length - run.Travelled);
            run.Travelled += distance;
            var from = body.Position;
            body.Slide(geometry, run.Direction * distance, deltaTime);
            run.IsBlocked = Vector2.Dot(body.Position - from, run.Direction) < distance * BlockedShare;
        }
    }
}

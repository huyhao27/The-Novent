using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Decides who an active attack touches. The only place that hits flyers, for species and boss alike.
    /// Every flyer counts as touched here, so the attacker knows it did not miss, but only this machine's
    /// own flyer takes the hit: the others run the same test on their machine.
    /// </summary>
    public sealed class FlyerStriker
    {
        private readonly IFlyers _flyers;

        public FlyerStriker(IFlyers flyers)
        {
            _flyers = flyers;
        }

        public void Strike(AttackRun run, CreatureBody attacker, IMapGeometry geometry, string sourceId)
        {
            var all = _flyers.All;
            for (var i = 0; i < all.Count; i++)
            {
                var flyer = all[i];
                // A dodge is not a hit: whoever is still in the way when it ends gets hit after all.
                if (flyer.Oxygen <= 0f || flyer.IsInvulnerable || run.HasHit(flyer.Owner)
                    || !IsTouching(run, attacker, geometry, flyer))
                {
                    continue;
                }
                if (ReferenceEquals(flyer, _flyers.Local) && !flyer.TakeHit(HitOn(flyer, run, attacker, sourceId)))
                {
                    continue;
                }
                run.MarkHit(flyer.Owner);
            }
        }

        private static bool IsTouching(AttackRun run, CreatureBody attacker, IMapGeometry geometry, IFlyer flyer)
        {
            var offset = flyer.Position - attacker.Position;
            var reach = flyer.Radius + run.Reach(attacker.Radius);
            if (offset.sqrMagnitude > reach * reach)
            {
                return false;
            }
            var definition = run.Definition;
            if (definition.Type == AttackShapes.Dash)
            {
                return true;
            }
            if (definition.Type == AttackShapes.Cone && Vector2.Angle(run.Direction, offset) > definition.Angle / 2f)
            {
                return false;
            }
            return run.IgnoresSight || geometry.HasLineOfSight(attacker.Position, flyer.Position);
        }

        private static FlyerHit HitOn(IFlyer flyer, AttackRun run, CreatureBody attacker, string sourceId)
        {
            var push = run.Direction;
            if (run.Definition.Type != AttackShapes.Dash)
            {
                // Blasts throw outwards, wherever the attacker is looking.
                var outwards = (flyer.Position - attacker.Position).normalized;
                push = outwards == Vector2.zero ? push : outwards;
            }
            HitReactionDef reaction = run.Definition.Reaction;
            return new FlyerHit
            {
                SourceId = sourceId,
                IsHazard = false,
                OxygenDamage = run.Definition.OxygenDamage,
                PushVelocity = push * reaction.KnockbackSpeed,
                PushSeconds = reaction.KnockbackSeconds,
                StunSeconds = reaction.ControlLockSeconds,
                InvulnerableSeconds = reaction.InvulnerableSeconds,
                InterruptsInteraction = reaction.IsInteractionInterrupt,
                InterruptsMining = reaction.IsMiningInterrupt,
                InterruptsCapture = reaction.IsCaptureInterrupt
            };
        }
    }
}

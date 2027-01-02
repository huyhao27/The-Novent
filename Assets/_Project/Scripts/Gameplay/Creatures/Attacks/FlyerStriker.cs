using Novent.Core.Session;
using System;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Decides who an active attack touches. The only place that hits flyers, for species and boss alike.
    /// The host applies Oxy damage and sends the hit reaction to the guest.
    /// </summary>
    public sealed class FlyerStriker
    {
        private readonly IFlyers _flyers;

        private readonly Action<PlayerId, FlyerHit> _onRemoteHit;

        /// <param name="onRemoteHit">A blow on a flyer another machine runs; that machine has to apply it.</param>
        public FlyerStriker(IFlyers flyers, Action<PlayerId, FlyerHit> onRemoteHit = null)
        {
            _flyers = flyers;
            _onRemoteHit = onRemoteHit;
        }

        public void Strike(AttackRun run, CreatureBody attacker, IMapGeometry geometry, string sourceId, float nose = 0f)
        {
            var all = _flyers.All;
            for (var i = 0; i < all.Count; i++)
            {
                var flyer = all[i];
                // A dodge is not a hit: whoever is still in the way when it ends gets hit after all.
                if (!flyer.IsOutside || flyer.IsSuffocating || flyer.Oxygen <= 0f || flyer.IsInvulnerable || run.HasHit(flyer.Owner)
                    || !IsTouching(run, attacker, geometry, flyer, nose))
                {
                    continue;
                }
                if (ReferenceEquals(flyer, _flyers.Local))
                {
                    if (!flyer.TakeHit(HitOn(flyer, run, attacker, sourceId)))
                    {
                        continue;
                    }
                }
                else
                {
                    var hit = HitOn(flyer, run, attacker, sourceId);
                    if (flyer.UsesHostOxygen && !flyer.TakeHit(hit))
                    {
                        continue;
                    }
                    _onRemoteHit?.Invoke(flyer.Owner, hit);
                }
                run.MarkHit(flyer.Owner);
            }
        }

        private static bool IsTouching(AttackRun run, CreatureBody attacker, IMapGeometry geometry, IFlyer flyer, float nose)
        {
            var offset = flyer.Position - attacker.Position;
            if (run.Definition.Type == AttackShapes.Line)
            {
                return InStrip(offset, run.Direction, run.Reach(attacker.Radius), run.Definition.Width / 2f, flyer.Radius)
                    && (run.IgnoresSight || geometry.HasLineOfSight(attacker.Position, flyer.Position));
            }
            if (nose > 0f && InStrip(offset, run.Direction, nose, run.Reach(attacker.Radius), flyer.Radius))
            {
                return true;
            }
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

        private static bool InStrip(Vector2 offset, Vector2 direction, float length, float halfWidth, float radius)
        {
            var along = Vector2.Dot(offset, direction);
            var across = Mathf.Abs(offset.x * direction.y - offset.y * direction.x);
            return along >= -radius && along <= length + radius && across <= halfWidth + radius;
        }

        private static FlyerHit HitOn(IFlyer flyer, AttackRun run, CreatureBody attacker, string sourceId)
        {
            var push = run.Direction;
            if (run.Definition.Type != AttackShapes.Dash && run.Definition.Type != AttackShapes.Line)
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

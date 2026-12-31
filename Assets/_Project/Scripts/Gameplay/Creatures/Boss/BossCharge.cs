using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Room geometry for Scrapmaw's moving attacks.</summary>
    internal sealed class BossCharge
    {
        private enum Obstacle { None, Wall, Pillar, Door, Boundary }

        private readonly BossFight _fight;
        private float _reboundLeft;
        private Vector2 _reboundDirection;
        private int _impactSequence;

        public BossCharge(BossFight fight)
        {
            _fight = fight;
        }

        private BossDef Definition => _fight.Definition;
        private BossArena Arena => _fight.Arena;
        private CreatureBody Body => _fight.Body.Body;

        public static bool IsRam(AttackDef attack) => attack.Type == AttackShapes.Dash && attack.WallStopGap <= 0f;

        public Vector2 AimAtPlayer() => Clamp(_fight.Target.Position, Body.Radius + Definition.WallInset);

        public bool IsPillarBlocking(AttackDef attack)
        {
            if (attack.Type != AttackShapes.Dash)
            {
                return false;
            }
            var toTarget = AimAtPlayer() - Body.Position;
            return DistanceToPillar(toTarget.normalized) < toTarget.magnitude - Body.Radius - _fight.Target.Radius;
        }

        public bool AimsThroughDoor(AttackDef attack, Vector2 aim)
        {
            return Probe((aim - Body.Position).normalized, attack.Length).obstacle == Obstacle.Door;
        }

        public Vector2 AimAtDoorFrame()
        {
            var door = Arena.Door;
            var side = _fight.Target.Position.y < door.Center.y ? -1f : 1f;
            return new Vector2(Arena.Area.xMin + Body.Radius,
                door.Center.y + side * (door.Size.y / 2f - Definition.DoorFrameInset));
        }

        public void Backstep(AttackRun run, float deltaTime)
        {
            var attack = run.Definition;
            if (attack.BackstepRun > 0f && Probe(run.Direction, attack.BackstepRun).distance < attack.BackstepRun)
            {
                TryMoveBack(-run.Direction * (attack.BackstepSpeed * deltaTime));
            }
        }

        public bool IsRebounding => _reboundLeft > StepTimer.Tolerance;

        public void StepRebound(float deltaTime)
        {
            if (_reboundLeft <= 0f)
            {
                return;
            }
            var distance = Mathf.Min(_reboundLeft, Definition.ReboundDistance / Definition.ReboundSeconds * deltaTime);
            _reboundLeft = TryMoveBack(_reboundDirection * distance) ? _reboundLeft - distance : 0f;
        }

        public void StopRebound() => _reboundLeft = 0f;

        public void Step(AttackRun run, AttackRunner attacks, float deltaTime)
        {
            var attack = run.Definition;
            var isRam = IsRam(attack);
            var step = attack.MoveSpeed * deltaTime;
            if (!isRam)
            {
                step = Mathf.Min(step, attack.Length - run.Travelled);
            }
            var (distance, obstacle) = Probe(run.Direction, step + attack.WallStopGap);
            var stops = distance - attack.WallStopGap <= step + StepTimer.Tolerance;
            var travel = stops ? Mathf.Max(0f, distance - attack.WallStopGap) : step;

            var before = Body.Position;
            Body.Slide(_fight.Geometry, run.Direction * travel, deltaTime);
            Body.ClampInside(Arena.Area);
            run.Travelled += travel;
            var nose = stops && !isRam ? distance - travel + Body.Radius : 0f;
            attacks.Strike(run, Body, _fight.Geometry, _fight.Body.Id, nose);

            if (isRam && run.HasHitAnyone)
            {
                if (stops)
                {
                    Body.Position = before;
                }
                Recover(run);
            }
            else if (isRam && stops && (obstacle == Obstacle.Wall || obstacle == Obstacle.Pillar))
            {
                var isPillar = obstacle == Obstacle.Pillar;
                var point = ContactPoint(run.Direction, isPillar);
                _reboundDirection = -run.Direction;
                _reboundLeft = Definition.ReboundDistance;
                Body.Stop();
                _fight.ExposeCore(new BossImpact(++_impactSequence, point, run.Direction, isPillar));
            }
            else if (stops || (!isRam && StepTimer.HasReached(run.Travelled, attack.Length))
                || StepTimer.HasReached(run.Elapsed, attack.ActiveSeconds))
            {
                Recover(run);
            }
        }

        private Vector2 ContactPoint(Vector2 direction, bool isPillar)
        {
            if (isPillar)
            {
                return Body.Position + (Arena.Core - Body.Position).normalized * Body.Radius;
            }
            var step = 2f * Definition.ContactProbe;
            var horizontal = direction.x == 0f ? 0f : Mathf.Sign(direction.x);
            var vertical = direction.y == 0f ? 0f : Mathf.Sign(direction.y);
            var normal = new Vector2(IsBlockedAt(new Vector2(horizontal * step, 0f)) ? horizontal : 0f,
                IsBlockedAt(new Vector2(0f, vertical * step)) ? vertical : 0f);
            return Body.Position + (normal == Vector2.zero ? direction : normal.normalized) * Body.Radius;
        }

        private bool IsBlockedAt(Vector2 offset)
        {
            var next = Body.Position + offset;
            return next != Clamp(next, Body.Radius) || !_fight.Geometry.IsFree(next, Body.Radius - Definition.ContactSkin);
        }

        private void Recover(AttackRun run)
        {
            run.EnterPhase(AttackPhase.Recovery);
            Body.Stop();
        }

        private bool TryMoveBack(Vector2 displacement)
        {
            if (IsBlockedAt(displacement))
            {
                return false;
            }
            Body.Position += displacement;
            return true;
        }

        private (float distance, Obstacle obstacle) Probe(Vector2 direction, float max)
        {
            var pillar = DistanceToPillar(direction);
            var limit = Mathf.Min(max, pillar);
            var probe = Definition.ContactProbe;
            var combinedRadius = Arena.CoreRadius + Body.Radius;
            for (var distance = probe; distance - probe < limit; distance += probe)
            {
                var next = Body.Position + direction * distance;
                if (Arena.CoreRadius > 0f && (next - Arena.Core).sqrMagnitude < combinedRadius * combinedRadius)
                {
                    continue;
                }
                if (!_fight.Geometry.IsFree(next, Body.Radius - Definition.ContactSkin))
                {
                    return (distance - probe, Obstacle.Wall);
                }
                if (next != Clamp(next, Body.Radius))
                {
                    var door = Arena.Door;
                    if (door != null && !door.IsBlocking && next.x < Arena.Area.xMin + Body.Radius
                        && Mathf.Abs(next.y - door.Center.y) < door.Size.y / 2f)
                    {
                        return (distance - probe, Obstacle.Door);
                    }
                    return (distance - probe, Obstacle.Boundary);
                }
            }
            return pillar <= max ? (pillar, Obstacle.Pillar) : (float.PositiveInfinity, Obstacle.None);
        }

        private float DistanceToPillar(Vector2 direction)
        {
            var offset = Arena.Core - Body.Position;
            var along = Vector2.Dot(offset, direction);
            var across = Mathf.Abs(offset.x * direction.y - offset.y * direction.x);
            if (Arena.CoreRadius <= 0f || along <= 0f || across >= Arena.CoreRadius + Body.Radius / 2f)
            {
                return float.PositiveInfinity;
            }
            var radius = Arena.CoreRadius + Body.Radius;
            return Mathf.Max(0f, along - Mathf.Sqrt(radius * radius - across * across));
        }

        private Vector2 Clamp(Vector2 position, float radius)
        {
            var area = Arena.Area;
            return new Vector2(Mathf.Clamp(position.x, area.xMin + radius, area.xMax - radius),
                Mathf.Clamp(position.y, area.yMin + radius, area.yMax - radius));
        }
    }
}

using Novent.Gameplay.Creatures;
using Novent.Gameplay.Gear;
using Novent.Gameplay.Gear.Tools;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Tests.Gameplay.Gear;
using Novent.Tests.Gameplay.Gear.Fakes;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    /// <summary>Runs the fight with a level-one Tether using the same aim, cooldown and damage requests as gear.</summary>
    internal sealed class BossFightPilot
    {
        private readonly CreatureTestWorld _world;
        private readonly FakeFlyer _flyer;
        private readonly float[] _path;
        private readonly ToolContext _toolContext;
        private readonly PlasmaTether _tether;

        public BossFightPilot(CreatureTestWorld world, FakeFlyer flyer, float[] path, MapScene scene)
        {
            _world = world;
            _flyer = flyer;
            _path = path;
            _toolContext = new ToolContext(flyer.Owner, GearRig.Content, world.Channel, world.System, new FakeEquipment(),
                new GearSettings(), 1f) { Scene = scene };
            _tether = new PlasmaTether(_toolContext);
        }

        public void Act()
        {
            var boss = _world.System.Boss;
            _world.System.TryGet(boss.Id, out var target);
            var body = (BossPart)target;
            _flyer.IsInvulnerable = body.Run.Definition?.Type == AttackShapes.Dash;
            var time = _world.Time + CreatureTestWorld.StepSeconds;
            var angle = _path[4] * time + _path[5];
            _flyer.Position = new Vector2(_path[0] + _path[2] * Mathf.Cos(angle), _path[1] + _path[3] * Mathf.Sin(angle));

            var toShoot = boss.IsCoreOpen ? body : FirstAnchor(boss.Id);
            var command = default(PlayerCommand);
            if (toShoot != null)
            {
                var point = toShoot.HitSegmentEnd is Vector2 end ? Vector2.Lerp(toShoot.Position, end, 0.5f) : toShoot.Position;
                FlyToShot(point);
                command = new PlayerCommand { IsAiming = true, AimPoint = point, FireHeld = true };
            }
            _toolContext.BeginStep(_flyer, command, CreatureTestWorld.StepSeconds);
            _tether.Step(new ToolStep(command, CreatureTestWorld.StepSeconds, isSelected: true, canFire: true, isStunned: false));
        }

        private void FlyToShot(Vector2 point)
        {
            var geometry = _toolContext.Scene.Geometry;
            for (var angle = 0; angle < 360; angle += 45)
            {
                var radians = angle * Mathf.Deg2Rad;
                var position = point + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * 3f;
                if (position.x > 40.5f && position.x < 55.5f && position.y > 0.5f && position.y < 11.5f
                    && geometry.IsFree(position, _flyer.Radius) && geometry.HasLineOfSight(position, point))
                {
                    _flyer.Position = position;
                    return;
                }
            }
        }

        private ICreature FirstAnchor(string bossId)
        {
            foreach (var target in _world.System.Active)
            {
                if (target.SpeciesId == bossId && target.HitSegmentEnd.HasValue)
                {
                    return target;
                }
            }
            return null;
        }
    }
}

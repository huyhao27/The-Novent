using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    /// <summary>
    /// Plays the boss fight by a fixed plan: flies an ellipse by the clock, shoots the anchors one by one
    /// and then the core whenever it is open.
    /// </summary>
    internal sealed class BossFightPilot
    {
        private const float ShotInterval = 0.8f;
        private const float ShotDamage = 3f;

        private readonly CreatureTestWorld _world;
        private readonly FakeFlyer _flyer;
        private readonly float[] _path;
        private float _shotIn;

        /// <param name="path">Centre x, z, radius x, z, radians per second, start angle.</param>
        public BossFightPilot(CreatureTestWorld world, FakeFlyer flyer, float[] path)
        {
            _world = world;
            _flyer = flyer;
            _path = path;
        }

        public void Fly(float time)
        {
            var angle = _path[4] * time + _path[5];
            _flyer.Position = new Vector2(_path[0] + _path[2] * Mathf.Cos(angle), _path[1] + _path[3] * Mathf.Sin(angle));
        }

        /// <summary>Call before each step.</summary>
        public void Act()
        {
            Fly(_world.Time + CreatureTestWorld.StepSeconds);
            _shotIn = Mathf.Max(0f, _shotIn - CreatureTestWorld.StepSeconds);
            var boss = _world.System.Boss;
            var target = boss.IsCoreOpen ? boss.Id : FirstAnchor(boss.Id);
            if (_shotIn <= 1e-4f && target != null)
            {
                _world.Hit(target, ShotDamage, GameIds.PlasmaTether);
                _shotIn = ShotInterval;
            }
        }

        private string FirstAnchor(string bossId)
        {
            foreach (var target in _world.System.Active)
            {
                if (target.SpeciesId == bossId && target.Id != bossId)
                {
                    return target.Id;
                }
            }
            return null;
        }
    }
}

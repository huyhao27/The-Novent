using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// An animal on the Tether (combat-driftlife 2.4, 3.3): a docile one is reeled in, the others pull
    /// away in jerks, a territorial one towards its own place.
    /// </summary>
    public sealed class CreatureStruggle
    {
        private readonly Creature _creature;
        private float _jerkSeconds;
        private float _twistDegrees;

        public CreatureStruggle(Creature creature)
        {
            _creature = creature;
        }

        public void Step(IFlyer holder, CreatureContext context, float deltaTime)
        {
            var body = _creature.Body;
            var species = _creature.Species;
            var settings = context.Settings;
            if (species.IsDocile)
            {
                if (Vector2.Distance(body.Position, holder.Position) > settings.StruggleStopDistance)
                {
                    _creature.Motor.MoveTo(holder.Position, species.Definition.Movement.DriftSpeed, context.HeldNavigation, deltaTime);
                }
                else
                {
                    body.Stop();
                }
                return;
            }

            _jerkSeconds -= deltaTime;
            if (_jerkSeconds <= 0f)
            {
                _jerkSeconds = _creature.Random.Range(settings.JerkMinSeconds, settings.JerkMaxSeconds);
                var limit = species.IsFleeing ? settings.FleeingTwist : settings.FightingTwist;
                _twistDegrees = _creature.Random.Range(-limit, limit);
            }
            var homeward = _creature.Group.Anchor - body.Position;
            var isPullingHome = species.IsTerritorial && homeward.magnitude > settings.StruggleStopDistance;
            var line = isPullingHome ? homeward : body.Position - holder.Position;
            var radians = (CreatureBody.AngleOf(line) + _twistDegrees) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            _creature.Motor.Move(direction, species.StruggleSpeed, context.HeldNavigation, deltaTime);
        }
    }
}

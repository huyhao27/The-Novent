using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// The room's energy core. In phase 2 it blasts everything around it whenever it is charged and the
    /// boss is close, boss included: luring the boss there opens its core.
    /// </summary>
    public sealed class RoomDischarge
    {
        private readonly BossDef _definition;
        private readonly CreatureBody _body;
        private readonly string _sourceId;

        public RoomDischarge(BossDef definition, Vector2 position)
        {
            _definition = definition;
            _body = new CreatureBody(position, 0f, 0f, 180f);
            _sourceId = definition.Id + ":CORE";
        }

        public AttackRun Run { get; } = new();

        public CreatureBody Body => _body;

        public float ChargeSeconds { get; set; }

        public bool IsReady => ChargeSeconds <= 0f && !Run.IsRunning;

        /// <summary>Returns true on the step it goes off with the boss in reach.</summary>
        public bool Step(Vector2 boss, bool isBossStunned, AttackRunner attacks, IMapGeometry geometry, IFlyer target, float deltaTime)
        {
            ChargeSeconds = StepTimer.CountDown(ChargeSeconds, deltaTime);
            var isBossNear = Vector2.Distance(boss, _body.Position) <= _definition.Discharge.Radius;
            if (IsReady && !isBossStunned && isBossNear)
            {
                Run.Begin(_definition.Discharge, _body.Facing, ignoresSight: true);
                ChargeSeconds = _definition.DischargeInterval;
            }
            if (!Run.IsRunning)
            {
                return false;
            }
            var wasCharging = Run.Phase == AttackPhase.Telegraph;
            if (!attacks.Step(Run, _body, geometry, target, _sourceId, deltaTime))
            {
                Run.End();
            }
            return wasCharging && Run.Phase == AttackPhase.Active && isBossNear;
        }
    }
}

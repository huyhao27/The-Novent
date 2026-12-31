using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Scrapmaw leaves the nest and alternates charges with short openings.</summary>
    public sealed class LooseState : BossState
    {
        public LooseState(BossFight fight) : base(fight)
        {
        }

        public override int Phase => 2;
        public override bool CanCoreOpen => true;

        public override void Enter()
        {
            var definition = Fight.Definition;
            var body = Fight.Body.Body;
            body.Radius = definition.BodyRadius;
            body.TurnSpeed = definition.Movement.TurnSpeed;
            body.Position = Fight.Arena.Core - Vector2.right * (Fight.Arena.CoreRadius + body.Radius + definition.NestExitClearance);
            body.ClampInside(Fight.Arena.Area);
            Fight.Body.BaseMood = CreatureMood.Chasing;
            Fight.Discharge.ChargeSeconds = definition.FirstDischargeDelay;
            Fight.StartPhase();
        }

        public override void Step(float deltaTime)
        {
            Fight.StepTurn(deltaTime);
            Fight.Body.BaseMood = Fight.IsCoreOpen ? CreatureMood.Stasis : CreatureMood.Chasing;
            Fight.StepDischarge(deltaTime);
        }
    }
}

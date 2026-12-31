using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>The room core attacks flyers while Scrapmaw is nearby and its shell is closed.</summary>
    public sealed class RoomDischarge
    {
        private readonly BossDef _definition;
        private readonly string _sourceId;

        public RoomDischarge(BossDef definition, Vector2 position)
        {
            _definition = definition;
            Body = new CreatureBody(position, 0f, 0f, 180f);
            _sourceId = definition.Id + ":CORE";
        }

        public AttackRun Run { get; } = new();
        public CreatureBody Body { get; }
        public float ChargeSeconds { get; set; }
        public bool IsReady => ChargeSeconds <= 0f && !Run.IsRunning;

        public void Step(Vector2 boss, bool isCoreOpen, float interval, float extraTelegraph, AttackRunner attacks,
            IMapGeometry geometry, IFlyer target, float deltaTime)
        {
            if (isCoreOpen)
            {
                Run.End();
                return;
            }
            ChargeSeconds = StepTimer.CountDown(ChargeSeconds, deltaTime);
            if (IsReady && Vector2.Distance(boss, Body.Position) <= _definition.Discharge.MaxRange)
            {
                Run.Begin(_definition.Discharge, Body.Facing, ignoresSight: true, extraTelegraph: extraTelegraph);
                ChargeSeconds = interval;
            }
            if (!Run.IsRunning)
            {
                return;
            }
            if (!attacks.Step(Run, Body, geometry, target, _sourceId, deltaTime))
            {
                Run.End();
            }
        }
    }
}

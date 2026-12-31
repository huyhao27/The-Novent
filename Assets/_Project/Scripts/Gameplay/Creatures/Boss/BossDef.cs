using System;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Scrapmaw's tuning, joined from ThamSoDon and the attack tables.</summary>
    public sealed class BossDef
    {
        public BossDef(IContentDatabase content, string id)
        {
            Id = id;
            var loose = id + "-P2";
            float Number(string field) => content.Number("BossDefinition", id, field);
            float Loose(string field) => content.Number("BossPhase", loose, field);

            CoreHp = Number("MaxHP");
            ResetSeconds = Number("ResetDelay");
            RetryTelegraphStep = Number("RetryTelegraphStep");
            RetryTelegraphMax = Number("RetryTelegraphMax");
            NestRadius = Number("NestRadius");
            AnchorInset = Number("AnchorInset");
            FirstAttackDelay = Number("FirstAttackDelay");
            FirstDischargeDelay = Number("FirstDischargeDelay");
            ChaseStopDistance = Number("ChaseStopDistance");
            PillarClearance = Number("PillarClearance");
            NestExitClearance = Number("NestExitClearance");
            WallInset = Number("WallInset");
            ContactProbe = Number("ContactProbe");
            ContactSkin = Number("ContactSkin");
            DoorReaims = (int)Number("DoorReaims");
            DoorFrameInset = Number("DoorFrameInset");
            AnchorHp = content.Number("BossPart", id + "-XT", "PartHP");
            AnchorRadius = content.Number("BossPart", id + "-NEO", "HitboxRadius");
            CoreRadius = content.Number("BossPart", id + "-LOI", "HitboxRadius");
            CrackStages = (int)content.Number("BossPart", id + "-LOI-NAC", "CrackStages");
            CoreOpenSeconds = content.Number("BossPart", id + "-LOI-NAC", "VulnerableDuration");
            TransitionSeconds = Loose("TransitionDuration");
            BodyRadius = Loose("BodyRadius");
            ReboundDistance = Loose("ReboundDistance");
            ReboundSeconds = Loose("ReboundDuration");
            Movement = new CreatureMovementDef(
                content.RequireRow("CreatureMovement", content.Word("BossPhase", loose, "MovementProfileID")));

            AnchorTurns = new[] { new Turn(content, id + "-P1-N1"), new Turn(content, id + "-P1-N2"), new Turn(content, id + "-P1-N3") };
            CoreTurn = new Turn(content, loose + "-LOI");
            HalfCoreTurn = new Turn(content, loose + "-LOI-NUA");
            Discharge = content.Attacks.Get("scrapmaw_room_discharge");
            Brake = content.Attacks.Get("scrapmaw_charge_repeat");
        }

        public string Id { get; }
        public float CoreHp { get; }
        public float ResetSeconds { get; }
        public float RetryTelegraphStep { get; }
        public float RetryTelegraphMax { get; }
        public float NestRadius { get; }
        public float AnchorInset { get; }
        public float FirstAttackDelay { get; }
        public float FirstDischargeDelay { get; }
        public float ChaseStopDistance { get; }
        public float PillarClearance { get; }
        public float NestExitClearance { get; }
        public float WallInset { get; }
        public float ContactProbe { get; }
        public float ContactSkin { get; }
        public int DoorReaims { get; }
        public float DoorFrameInset { get; }
        public float AnchorHp { get; }
        public float AnchorRadius { get; }
        public float CoreRadius { get; }
        public int CrackStages { get; }
        public float CoreOpenSeconds { get; }
        public float TransitionSeconds { get; }
        public float BodyRadius { get; }
        public float ReboundDistance { get; }
        public float ReboundSeconds { get; }
        public CreatureMovementDef Movement { get; }
        public AttackDef Discharge { get; }
        public AttackDef Brake { get; }

        internal Turn[] AnchorTurns { get; }
        internal Turn CoreTurn { get; }
        internal Turn HalfCoreTurn { get; }

        internal sealed class Turn
        {
            private const string PhaseTable = "BossPhase";

            public Turn(IContentDatabase content, string phase)
            {
                Interval = content.Number(PhaseTable, phase, "AttackInterval");
                content.TryNumber(PhaseTable, phase, "TransitionDuration", out var rest);
                AnchorRest = rest;
                content.TryNumber(PhaseTable, phase, "BaitInterval", out var discharge);
                DischargeInterval = discharge;
                Open = ReadSet(content, phase, "AvailableAttackSetID");
                Follow = ReadSet(content, phase, "FollowUpAttackSetID");
                Close = ReadSet(content, phase, "ClosingAttackSetID");
            }

            public float Interval { get; }
            public float AnchorRest { get; }
            public float DischargeInterval { get; }
            public AttackDef[] Open { get; }
            public AttackDef[] Follow { get; }
            public AttackDef[] Close { get; }

            private static AttackDef[] ReadSet(IContentDatabase content, string phase, string field)
            {
                foreach (var row in content.Rows("ThamSoDon"))
                {
                    if (row.Id != $"{PhaseTable}/{phase}/{field}")
                    {
                        continue;
                    }
                    var ids = content.RequireRow("AttackSet", row.Text("Value")).List("AttackIDs");
                    var attacks = new AttackDef[ids.Count];
                    for (var i = 0; i < ids.Count; i++)
                    {
                        attacks[i] = content.Attacks.Get(ids[i]);
                    }
                    return attacks;
                }
                return Array.Empty<AttackDef>();
            }
        }
    }
}

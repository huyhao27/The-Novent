using System;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Numbers of the Scrapmaw fight (combat-driftlife 2.12), joined from the Boss* values and the attack tables.</summary>
    public sealed class BossDef
    {
        private const string PartTable = "BossPart";
        private const string PhaseTable = "BossPhase";

        public BossDef(IContentDatabase content, string id)
        {
            Id = id;
            var anchor = id + "-NEO";
            var core = id + "-LOI";
            var nested = id + "-P1";
            var loose = id + "-P2";

            CoreHp = content.Number("BossDefinition", id, "MaxHP");
            ResetSeconds = content.Number("BossDefinition", id, "ResetDelay");
            AnchorHp = content.Number(PartTable, anchor, "PartHP");
            AnchorRadius = content.Number(PartTable, anchor, "HitboxRadius");
            CoreRadius = content.Number(PartTable, core, "HitboxRadius");
            MissedLungeOpenSeconds = content.Number(PartTable, core, "VulnerableDurationA");
            BaitedOpenSeconds = content.Number(PartTable, core, "VulnerableDurationB");

            Sweep = FindAttack(content, nested, AttackShapes.Cone);
            SweepInterval = content.Number(PhaseTable, nested, "AttackInterval");
            if (content.TryNumber(PhaseTable, nested, "SummonCount", out var count) && count > 0f)
            {
                SummonCount = (int)count;
                SummonSpeciesId = content.Word(PhaseTable, nested, "SummonCreatureID");
                SummonInterval = content.Number(PhaseTable, nested, "SummonInterval");
                SummonCap = (int)content.Number(PhaseTable, nested, "SummonCap");
            }

            TransitionSeconds = content.Number(PhaseTable, loose, "TransitionDuration");
            Lunge = FindAttack(content, loose, AttackShapes.Dash);
            LungeInterval = content.Number(PhaseTable, loose, "AttackInterval");
            Discharge = FindAttack(content, loose, AttackShapes.Area);
            DischargeInterval = content.Number(PhaseTable, loose, "BaitInterval");
            Movement = new CreatureMovementDef(
                content.RequireRow("CreatureMovement", content.Word(PhaseTable, loose, "MovementProfileID")));
        }

        public string Id { get; }

        public float CoreHp { get; }

        /// <summary>Everyone away this long and the fight starts over.</summary>
        public float ResetSeconds { get; }

        public float AnchorHp { get; }

        public float AnchorRadius { get; }

        /// <summary>Hit radius of the open core.</summary>
        public float CoreRadius { get; }

        public float MissedLungeOpenSeconds { get; }

        /// <summary>Core open and boss stunned after the room discharge caught it.</summary>
        public float BaitedOpenSeconds { get; }

        public AttackDef Sweep { get; }

        /// <summary>From the start of one sweep to the next.</summary>
        public float SweepInterval { get; }

        /// <summary>0 = the boss calls nobody.</summary>
        public int SummonCount { get; }

        public string SummonSpeciesId { get; }

        public float SummonInterval { get; }

        /// <summary>Called animals alive at once.</summary>
        public int SummonCap { get; }

        /// <summary>Nothing hurts it and it does nothing while it leaves the nest.</summary>
        public float TransitionSeconds { get; }

        public AttackDef Lunge { get; }

        public float LungeInterval { get; }

        /// <summary>The room core's blast, which the boss can be lured into.</summary>
        public AttackDef Discharge { get; }

        public float DischargeInterval { get; }

        /// <summary>Between lunges.</summary>
        public CreatureMovementDef Movement { get; }

        private static AttackDef FindAttack(IContentDatabase content, string phase, string type)
        {
            var set = content.Word(PhaseTable, phase, "AvailableAttackSetID");
            foreach (var id in content.RequireRow("AttackSet", set).List("AttackIDs"))
            {
                var attack = content.Attacks.Get(id);
                if (attack.Type == type)
                {
                    return attack;
                }
            }
            throw new InvalidOperationException($"Attack set '{set}' of boss phase '{phase}' has no {type} attack.");
        }
    }
}

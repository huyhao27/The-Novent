using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>One shot per press; freezes a creature without hurting it.</summary>
    public sealed class StasisGun : Gun
    {
        public StasisGun(ToolContext context)
            : base(GameIds.StasisGun, context)
        {
        }

        public override Verdict Check(ICreature creature)
        {
            return IsImmune(creature) ? GearText.StasisImmune : Verdict.Ok;
        }

        protected override void Shoot(ICreature hit)
        {
            Context.PublishShot(Id, hit);
            if (hit == null)
            {
                return;
            }
            if (IsImmune(hit))
            {
                Context.PostNotice(GearText.StasisImmune.Reason);
                // The boss shows its own armour; the immune mark is for animals.
                if (hit.SpeciesId != GameIds.Boss)
                {
                    Context.PublishResisted(Id, hit);
                }
                return;
            }
            // The gun's own seconds: the host scales them by species.
            Context.Requests.Send(new StunCreatureRequest { CreatureId = hit.Id, Seconds = Stats.StasisSeconds });
        }

        private bool IsImmune(ICreature creature)
        {
            return !Context.Content.Creatures.TryGet(creature.SpeciesId, out var species)
                || species.Stasis == null
                || species.Stasis.IsImmune;
        }
    }
}

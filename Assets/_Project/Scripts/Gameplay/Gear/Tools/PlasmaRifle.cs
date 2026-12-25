using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>One heavy shot per pull; only kills. Outranges the screen, so it hits only what can be seen.</summary>
    public sealed class PlasmaRifle : Gun
    {
        public PlasmaRifle(ToolContext context)
            : base(GameIds.PlasmaRifle, context)
        {
        }

        protected override bool NeedsSight => true;

        protected override void Shoot(ICreature hit)
        {
            Context.PublishShot(Id, hit);
            if (hit != null)
            {
                Context.Damage(hit, Stats.Damage, Id);
            }
        }
    }
}

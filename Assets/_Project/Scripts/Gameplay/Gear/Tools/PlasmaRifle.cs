using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Input;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>Fires as long as the trigger is held; only kills.</summary>
    public sealed class PlasmaRifle : Gun
    {
        public PlasmaRifle(ToolContext context)
            : base(GameIds.PlasmaRifle, context)
        {
        }

        protected override bool IsTriggered(in PlayerCommand command)
        {
            return command.FireHeld || command.FirePressed;
        }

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

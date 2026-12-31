using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>
    /// A pulse hurts first, then holds capturable prey. Holding repeats pulses only on Scrapmaw.
    /// </summary>
    public sealed class PlasmaTether : Gun
    {
        private readonly CaptureBeam _beam;

        public PlasmaTether(ToolContext context)
            : base(GameIds.PlasmaTether, context)
        {
            _beam = new CaptureBeam(context);
        }

        public override ToolBeam Beam => _beam.IsActive
            ? new ToolBeam(_beam.TargetId, _beam.Progress, _beam.Grace, _beam.IsSlipping)
            : ToolBeam.None;

        public override void Step(in ToolStep step)
        {
            base.Step(step);
            _beam.Step(step, Stats.CaptureSecondsMultiplier);
        }

        public override void Release()
        {
            _beam.End();
        }

        public override void HandleHit(in FlyerHit hit)
        {
            if (hit.InterruptsCapture)
            {
                _beam.Escape();
            }
        }

        public override Verdict Check(ICreature creature)
        {
            if (!creature.IsTargetable)
            {
                return GearText.Shielded;
            }
            // The boss is only ever shot at.
            return creature.SpeciesId == GameIds.Boss ? Verdict.Ok : CheckCapture(creature, creature.Hp);
        }

        protected override bool IsTriggered(in PlayerCommand command)
        {
            return command.FirePressed || (command.FireHeld && !_beam.IsActive
                && Context.FindCreature(Stats.Range)?.SpeciesId == GameIds.Boss);
        }

        protected override void Shoot(ICreature hit)
        {
            if (!_beam.IsActive)
            {
                // While a beam holds, the pulse is part of it: no recoil and no new flash.
                Context.PublishShot(Id, hit);
            }
            if (_beam.IsActive && _beam.TargetId != hit?.Id)
            {
                _beam.Escape();
            }
            if (hit == null)
            {
                return;
            }

            var hpLeft = Context.Damage(hit, Stats.Damage, Id);
            if (hpLeft <= 0f || hit.SpeciesId == GameIds.Boss)
            {
                _beam.End();
                return;
            }

            var verdict = CheckCapture(hit, hpLeft);
            if (!verdict.IsOk)
            {
                _beam.End();
                Context.PostNotice(verdict.Reason);
                if (IsBeyondTether(verdict))
                {
                    Context.PublishResisted(Id, hit);
                }
                return;
            }
            if (!_beam.IsActive && Context.Content.Creatures.TryGet(hit.SpeciesId, out var species))
            {
                _beam.Begin(hit, species.Capture);
            }
        }

        private Verdict CheckCapture(ICreature creature, float hp)
        {
            if (creature.Mood == CreatureMood.Struggling && creature.Id != _beam.TargetId)
            {
                return GearText.HeldByOther;
            }
            var capture = Context.Content.Creatures.TryGet(creature.SpeciesId, out var species) ? species.Capture : null;
            return CaptureRules.CheckTether(capture, Stats, hp / creature.MaxHp, Context.ResistanceScale);
        }

        // Too healthy or already held can change with the next shot; a wrong species or level cannot.
        private static bool IsBeyondTether(in Verdict verdict)
        {
            var key = verdict.Reason.Key;
            return key == GearText.TetherLevelKey || key == GearText.NotCapturable.Reason.Key;
        }
    }
}

using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>Trigger, fire interval and ammo shared by every tool with a row in EquipmentLevelStats.csv.</summary>
    public abstract class Gun : ITool
    {
        private const int Unlimited = -1;

        private int _cooldownSteps;
        private int _intervalSteps;

        protected Gun(string id, ToolContext context)
        {
            Id = id;
            Context = context ?? throw new ArgumentNullException(nameof(context));
            Refresh();
            // Full at the start of every trip, for free. Switching slots never refills.
            Ammo = AmmoCapacity;
        }

        public string Id { get; }
        public float Range => Stats.Range;
        public float CooldownRatio => _cooldownSteps > 0 ? _cooldownSteps / (float)_intervalSteps : 0f;
        public int Ammo { get; private set; }
        public int AmmoCapacity => Stats.AmmoCapacity > 0 ? Stats.AmmoCapacity : Unlimited;
        public virtual ToolBeam Beam => ToolBeam.None;

        protected ToolContext Context { get; }
        protected WeaponLevelDef Stats { get; private set; }

        public void Refresh()
        {
            var level = Context.LevelOf(Id);
            Stats = Context.Content.Weapon(Id, level) ?? Stats
                ?? throw new InvalidOperationException($"EquipmentLevelStats has no row for {Id} level {level}.");
        }

        public virtual void Step(in ToolStep step)
        {
            _cooldownSteps = Math.Max(0, _cooldownSteps - 1);
            if (!step.IsSelected || !step.CanFire || _cooldownSteps > 0 || !IsTriggered(step.Command)
                || !TrySpendAmmo(step.Command))
            {
                return;
            }
            _intervalSteps = SimulationSteps.From(Stats.FireInterval, step.DeltaTime);
            _cooldownSteps = _intervalSteps;
            var hit = FindTarget(Stats.Range, out _, out var isPracticeHit);
            if (isPracticeHit)
            {
                Release();
                Context.PublishPracticeShot(Id);
                return;
            }
            Shoot(hit);
        }

        internal ICreature FindTarget(float range, out float distance, out bool isPracticeHit)
        {
            var creature = Context.FindCreature(range, NeedsSight, out distance);
            isPracticeHit = Context.TryHitPracticeBuoy(creature != null ? distance : range, NeedsSight, out var buoyDistance);
            if (isPracticeHit)
            {
                distance = buoyDistance;
                return null;
            }
            return creature;
        }

        public virtual void Release()
        {
        }

        public virtual void HandleHit(in FlyerHit hit)
        {
        }

        public virtual Verdict Check(ICreature creature)
        {
            return creature.IsTargetable ? Verdict.Ok : GearText.Shielded;
        }

        public Verdict Check(MapNode node)
        {
            return MiningRules.Check(Context.Content, node.Definition, Id, Context.LevelOf(Id));
        }

        /// <summary>True = passes by what is not on the shooter's screen yet.</summary>
        protected virtual bool NeedsSight => false;

        protected virtual bool IsTriggered(in PlayerCommand command)
        {
            return command.FirePressed;
        }

        /// <param name="hit">What the shot reached; null when it missed.</param>
        protected abstract void Shoot(ICreature hit);

        private bool TrySpendAmmo(in PlayerCommand command)
        {
            if (Ammo == Unlimited)
            {
                return true;
            }
            if (Ammo > 0)
            {
                Ammo--;
                return true;
            }
            if (command.FirePressed)
            {
                Context.PostNotice(GearText.NoAmmo.Reason);
            }
            return false;
        }
    }
}

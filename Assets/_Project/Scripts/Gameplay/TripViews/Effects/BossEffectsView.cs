using System;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The fight with Scrapmaw: anchors, shell, open core, phases, death.</summary>
    public sealed class BossEffectsView : TripView
    {
        private const string Anchor = "Anchor";
        private const string Core = "Core";
        private const string Roar = "Roar";
        private const string Free = "Free";
        private const float CoreHeight = 0.4f;
        // In its usual stance the crystal sits right of the middle.
        private const float CoreSide = 0.3f;
        private const float AnchorHeight = 0.9f;
        private const float FloorHeight = 0.1f;
        private const float RoomCoreRadius = 1f;

        private readonly LiveViews<string, Part> _anchors;
        private readonly AttackEffects _attack;
        private readonly AttackEffects _roomCore;
        private int _phase;
        private bool _isRoaring;
        private float _openLeft;
        private int _impactSequence;

        public BossEffectsView(TripViewKit kit)
            : base(kit)
        {
            _anchors = new LiveViews<string, Part>(_ => new Part { Attack = new AttackEffects(kit) }, HandleAnchorGone);
            _attack = new AttackEffects(kit);
            _roomCore = new AttackEffects(kit);
            EventBus<CreatureHitEvent>.Subscribe(HandleHit);
            EventBus<CreatureResistedEvent>.Subscribe(HandleResisted);
            EventBus<BossDefeatedEvent>.Subscribe(HandleDefeated);
        }

        public override void Refresh(in TripFrame frame)
        {
            var boss = Kit.Game.Creatures.Boss;
            if (boss == null || !Kit.Game.Creatures.TryGet(GameIds.Boss, out var body))
            {
                _phase = 0;
                _impactSequence = 0;
                _openLeft = 0f;
                return;
            }

            if (boss.LastImpact == null)
            {
                _impactSequence = 0;
            }
            else if (boss.LastImpact is { } impact && impact.Sequence != _impactSequence)
            {
                _impactSequence = impact.Sequence;
                Kit.Vfx.Emit("boss:vach", GameIds.Boss, null,
                    (impact.Point - impact.Direction).ToWorld(AnchorHeight), impact.Point.ToWorld(AnchorHeight), VfxArgs.Default);
            }

            PlayAnchors(frame);
            _attack.Play(GameIds.Boss, body.Attack, body.Position.ToWorld(CoreHeight), body.HitRadius, frame, true);
            _roomCore.Play(GameIds.Boss, boss.RoomCoreAttack, boss.RoomCorePosition.ToWorld(RoomCoreRadius), RoomCoreRadius, frame, false);
            PlayPhase(boss, body, frame.DeltaTime);
            PlayCore(boss, frame.DeltaTime);
        }

        public override void Dispose()
        {
            EventBus<CreatureHitEvent>.Unsubscribe(HandleHit);
            EventBus<CreatureResistedEvent>.Unsubscribe(HandleResisted);
            EventBus<BossDefeatedEvent>.Unsubscribe(HandleDefeated);
        }

        protected override void OnLeave()
        {
            _anchors.Clear();
            _impactSequence = 0;
            _phase = 0;
            _openLeft = 0f;
        }

        private static bool IsAnchor(string id)
        {
            return id.Length > GameIds.Boss.Length && id.StartsWith(GameIds.Boss, StringComparison.Ordinal);
        }

        private static Vector3 CrystalOf(IBoss boss)
        {
            var side = boss.IsStunned ? 0f : CoreSide;
            return (boss.Position + new Vector2(side, -side)).ToWorld(CoreHeight);
        }

        private void PlayAnchors(in TripFrame frame)
        {
            _anchors.Begin();
            var parts = Kit.Game.Creatures.Active;
            for (var i = 0; i < parts.Count; i++)
            {
                if (!IsAnchor(parts[i].Id))
                {
                    continue;
                }

                var part = _anchors.Use(parts[i].Id);
                var place = parts[i].Position.ToWorld(AnchorHeight);
                part.Attack.Play(GameIds.Boss, parts[i].Attack, place, parts[i].HitRadius, frame, false);
                var state = BossLook.AnchorState(parts[i].Hp, parts[i].MaxHp);
                if (part.State != null && part.State != state)
                {
                    Change(part, state, place);
                }

                part.State = state;
                part.Place = place;
            }

            _anchors.End();
        }

        private void Change(Part part, string state, Vector3 place)
        {
            if (state == VisualStates.Broken)
            {
                Break(place);
            }
            else if (state == VisualStates.Cracked)
            {
                Kit.Vfx.Emit(VfxEvents.BossCrack, GameIds.Boss, Anchor, Kit.LocalPosition.ToWorld(AnchorHeight), place, VfxArgs.Default);
            }
            else
            {
                Kit.Vfx.Emit(VfxEvents.BossRegrow, GameIds.Boss, Anchor, place);
            }
        }

        private void Break(Vector3 place)
        {
            // Bits fly back towards whoever shot.
            Kit.Vfx.Emit(VfxEvents.BossBreak, GameIds.Boss, Anchor, Kit.LocalPosition.ToWorld(AnchorHeight), place, VfxArgs.Default);
            if (Kit.Game.Creatures.Boss is { } boss)
            {
                Kit.Vfx.Emit(VfxEvents.BossRecoil, GameIds.Boss, null, boss.Position.ToWorld(FloorHeight));
            }
        }

        // A destroyed anchor may leave the list in the same step in which its last hit lands.
        private void HandleAnchorGone(Part part)
        {
            if (Scene != null && part.State != VisualStates.Broken && Kit.Game.Creatures.Boss is { IsFighting: true })
            {
                Break(part.Place);
            }
        }

        private void PlayPhase(IBoss boss, ICreature body, float deltaTime)
        {
            var floor = boss.Position.ToWorld(FloorHeight);
            if (_phase == 1 && boss.Phase > 1)
            {
                Kit.Vfx.Emit(VfxEvents.BossPhase, GameIds.Boss, Roar, floor);
                _isRoaring = true;
            }

            _phase = boss.Phase;
            if (!_isRoaring)
            {
                return;
            }

            // It tears itself loose for as long as it stays calm in its second phase.
            if (body.Mood == CreatureMood.Calm)
            {
                Kit.Vfx.Sustain(VfxEvents.BossRoar, GameIds.Boss, null, floor, floor, deltaTime, VfxArgs.Default);
            }
            else
            {
                _isRoaring = false;
                Kit.Vfx.Emit(VfxEvents.BossPhase, GameIds.Boss, Free, floor);
            }
        }

        private void PlayCore(IBoss boss, float deltaTime)
        {
            var left = boss.IsCoreOpen ? boss.CoreOpenRemaining : 0f;
            var crystal = CrystalOf(boss);
            if (left > 0f)
            {
                if (_openLeft <= 0f)
                {
                    Kit.Vfx.Emit(VfxEvents.BossOpen, GameIds.Boss, null, crystal);
                }
                else if (Mathf.CeilToInt(BossBeat.Left(left)) < Mathf.CeilToInt(BossBeat.Left(_openLeft)))
                {
                    Kit.Vfx.Emit(VfxEvents.BossBeat, GameIds.Boss, null, crystal);
                }

                Kit.Vfx.Sustain(VfxEvents.BossExposed, GameIds.Boss, null, crystal, crystal, deltaTime, VfxArgs.Default);
            }
            else if (_openLeft > 0f)
            {
                Kit.Vfx.Emit(VfxEvents.BossClose, GameIds.Boss, null, crystal);
            }

            _openLeft = left;
        }

        private void HandleHit(CreatureHitEvent e)
        {
            if (Scene != null && e.CreatureId.StartsWith(GameIds.Boss, StringComparison.Ordinal))
            {
                if (e.Amount <= 0f)
                {
                    Deflect(e.Position);
                    return;
                }

                var isAnchor = IsAnchor(e.CreatureId);
                var place = isAnchor || Kit.Game.Creatures.Boss == null
                    ? e.Position.ToWorld(AnchorHeight)
                    : CrystalOf(Kit.Game.Creatures.Boss);
                var from = Kit.LocalPosition.ToWorld(place.y);
                Kit.Vfx.Emit(VfxEvents.BossHurt, GameIds.Boss, isAnchor ? Anchor : Core, from, place, VfxArgs.Default);
                Kit.Vfx.Emit("boss:trung", GameIds.Boss, null, from, place, VfxArgs.Default);
            }
        }

        private void HandleResisted(CreatureResistedEvent e)
        {
            if (Scene != null && e.CreatureId.StartsWith(GameIds.Boss, StringComparison.Ordinal))
            {
                Deflect(e.Position);
            }
        }

        private void Deflect(Vector2 position)
        {
            Kit.Vfx.Emit(VfxEvents.BossDeflect, GameIds.Boss, null,
                Kit.LocalPosition.ToWorld(CoreHeight), position.ToWorld(CoreHeight), VfxArgs.Default);
        }

        private void HandleDefeated(BossDefeatedEvent e)
        {
            if (Scene == null)
            {
                return;
            }

            _openLeft = 0f;
            var effects = Kit.Settings.Effects;
            var place = e.Position.ToWorld(CoreHeight);
            if (!Kit.Effects.TryPlay(effects.CreatureDied, place, Vector2.zero, effects.Seconds))
            {
                Kit.Vfx.Emit(VfxEvents.BossDeath, GameIds.Boss, null, place);
            }
        }

        private sealed class Part
        {
            public AttackEffects Attack;
            public string State;
            public Vector3 Place;
        }
    }
}

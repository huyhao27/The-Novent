using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The suit: thruster, dash, hits and leaks, breath and Oxygen, things going in and out of the bag.</summary>
    public sealed class PlayerEffectsView : TripView
    {
        private const string Brake = "Brake";
        private const string Heavy = "Heavy";
        private const string Light = "Light";
        // Oxygen a single hit takes from which on it shakes the screen.
        private const float HeavyDamage = 15f;
        private const float LeakSeconds = 1.2f;
        private const float GhostSeconds = 0.09f;
        private const float ChestHeight = 0.7f;
        private const float VisorHeight = 1.03f;
        private const float NozzleHeight = 0.5f;
        private const float NozzleBack = 0.25f;
        private const float BagBack = 0.15f;
        private const float ItemHeight = 0.3f;
        private const float PickupReach = 3f;
        private const float DropReach = 1.5f;
        // Slower than this with the stick pushed means speeding up, u/s.
        private const float CruiseSpeed = 4.8f;
        private const float TurnDot = 0.7f;
        private const float MinPush = 0.1f;
        private const float MinBrakeSpeed = 0.8f;

        private readonly LiveViews<PlayerId, Suit> _suits;
        private readonly LiveViews<string, Memo> _drops;
        private bool _isSettled;
        private float _untilBreath;
        private float _bottleLeft;

        public PlayerEffectsView(TripViewKit kit)
            : base(kit)
        {
            _suits = new LiveViews<PlayerId, Suit>(_ => new Suit(), _ => { });
            _drops = new LiveViews<string, Memo>(_ => new Memo(), HandleDropGone);
            EventBus<PlayerDashedEvent>.Subscribe(HandleDashed);
            EventBus<PlayerHitEvent>.Subscribe(HandleHit);
            EventBus<CacheUsedEvent>.Subscribe(HandleCacheUsed);
            EventBus<NodeTakenEvent>.Subscribe(HandleNodeTaken);
        }

        public override void Refresh(in TripFrame frame)
        {
            var local = Kit.Game.Flyers.Local;
            if (local != null)
            {
                Kit.Vfx.Chest = (Kit.LocalPosition - local.Facing * BagBack).ToWorld(ChestHeight);
            }

            _suits.Begin();
            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count; i++)
            {
                var place = Vector2.LerpUnclamped(flyers[i].PreviousPosition, flyers[i].Position, frame.Alpha);
                Play(flyers[i], flyers[i] == local, place, _suits.Use(flyers[i].Owner), frame.DeltaTime);
            }

            _suits.End();
            if (local != null)
            {
                Breathe(local, frame.DeltaTime);
                Refill(local, frame.DeltaTime);
            }

            WatchDrops();
        }

        public override void Dispose()
        {
            EventBus<PlayerDashedEvent>.Unsubscribe(HandleDashed);
            EventBus<PlayerHitEvent>.Unsubscribe(HandleHit);
            EventBus<CacheUsedEvent>.Unsubscribe(HandleCacheUsed);
            EventBus<NodeTakenEvent>.Unsubscribe(HandleNodeTaken);
        }

        protected override void OnLeave()
        {
            _suits.Clear();
            _drops.Clear();
            _isSettled = false;
        }

        private void Play(IFlyer flyer, bool isLocal, Vector2 place, Suit suit, float deltaTime)
        {
            var speed = flyer.Velocity.magnitude;
            var way = speed > MinPush ? flyer.Velocity / speed : flyer.Facing;
            var isDashing = flyer.State == FlyerState.Dashing;
            // Only the local stick is known; the others push whenever they move.
            var push = isLocal && Kit.Game.Commands != null ? Kit.Game.Commands.Current.Move : way;
            var isBraking = isLocal && Kit.Game.Commands != null && Kit.Game.Commands.Current.BrakeHeld;
            var isPushing = isDashing || (flyer.State == FlyerState.Flying && !isBraking && push.sqrMagnitude > MinPush * MinPush &&
                (isLocal || speed > Kit.Settings.Motion.IdleSpeed));
            var isBoosting = speed < CruiseSpeed || Vector2.Dot(push.normalized, way) < TurnDot;
            suit.Jet.Step(way, isPushing, isBoosting, isDashing, Kit.Comfort.IsMotionReduced, deltaTime);
            if (suit.Jet.Strength > 0f)
            {
                var args = VfxArgs.Default;
                args.Strength = suit.Jet.Strength;
                args.Stretch = suit.Jet.Stretch;
                args.Turns = suit.Jet.Turns;
                args.Lag = suit.Jet.Lag;
                var nozzle = place - way * NozzleBack;
                Kit.Vfx.Sustain(VfxEvents.Jet, null, null, nozzle.ToWorld(NozzleHeight), (nozzle - way).ToWorld(NozzleHeight), deltaTime, args);
            }

            if (isBraking && speed > MinBrakeSpeed)
            {
                Kit.Vfx.Sustain(VfxEvents.Thrust, null, Brake, (place + way * ItemHeight).ToWorld(NozzleHeight),
                    (place + way).ToWorld(NozzleHeight), deltaTime, VfxArgs.Default);
            }

            suit.LeakLeft -= deltaTime;
            if (suit.LeakLeft > 0f)
            {
                Kit.Vfx.Sustain(VfxEvents.Leak, null, null, (place - suit.HitWay * 0.2f).ToWorld(ChestHeight),
                    (place - suit.HitWay).ToWorld(ChestHeight + 0.1f), deltaTime, VfxArgs.Default);
            }

            if (suit.GhostLeft > 0f)
            {
                suit.GhostLeft -= deltaTime;
                if (suit.GhostLeft <= 0f && isDashing)
                {
                    LeaveGhost(place);
                }
            }
        }

        private void LeaveGhost(Vector2 place)
        {
            if (!Kit.Comfort.IsMotionReduced)
            {
                Kit.Vfx.Emit(VfxEvents.DashGhost, null, null, place.ToWorld(NozzleHeight));
            }
        }

        private void Breathe(IFlyer local, float deltaTime)
        {
            _untilBreath -= deltaTime;
            var share = local.MaxOxygen > 0f ? local.Oxygen / local.MaxOxygen : 0f;
            var level = OxygenBreath.LevelOf(share);
            if (level == null || _untilBreath > 0f)
            {
                return;
            }

            _untilBreath = OxygenBreath.GapAt(share);
            var here = Kit.LocalPosition;
            var facing = local.Facing;
            // Seen from behind there is no visor, only the breath at the shoulders.
            if (IsoView.ToScreen(facing).y < 0.1f)
            {
                var visor = (here + facing * 0.05f).ToWorld(VisorHeight);
                var args = VfxArgs.Default;
                args.FollowsChest = true;
                Kit.Vfx.Emit(VfxEvents.OxygenFog, null, level, visor, visor, args);
                Kit.Vfx.Emit(VfxEvents.OxygenBreath, null, level, (here + facing * 0.16f).ToWorld(0.98f), (here + facing).ToWorld(1f), VfxArgs.Default);
            }

            var side = new Vector2(-facing.y, facing.x);
            Vent(level, here, side);
            Vent(level, here, -side);
        }

        private void Vent(string level, Vector2 here, Vector2 side)
        {
            Kit.Vfx.Emit(VfxEvents.OxygenVent, null, level, (here + side * 0.2f).ToWorld(0.72f), (here + side).ToWorld(0.8f), VfxArgs.Default);
        }

        private void Refill(IFlyer local, float deltaTime)
        {
            if (Kit.Game.Interactions?.Hold is { } hold)
            {
                var kind = hold.Option.Kind;
                if (kind == InteractionKinds.Bottle || kind == InteractionKinds.Cache)
                {
                    var from = kind == InteractionKinds.Cache
                        ? hold.Option.Position.ToWorld(ChestHeight)
                        : (Kit.LocalPosition + local.Facing * 0.45f).ToWorld(0.9f);
                    Kit.Vfx.Sustain(VfxEvents.OxygenHold, null, kind, from, Kit.LocalPosition.ToWorld(ChestHeight), deltaTime, VfxArgs.Default);
                }
            }

            if (local.BottleRestoreLeft > _bottleLeft)
            {
                Gain(InteractionKinds.Bottle);
            }

            _bottleLeft = local.BottleRestoreLeft;
        }

        private void Gain(string source)
        {
            var args = VfxArgs.Default;
            args.FollowsChest = true;
            Kit.Vfx.Emit(VfxEvents.OxygenGain, null, source, Kit.Vfx.Chest, Kit.Vfx.Chest, args);
        }

        private void Pick(Vector2 place)
        {
            var args = VfxArgs.Default;
            args.FollowsChest = true;
            Kit.Vfx.Emit(VfxEvents.Pickup, null, null, place.ToWorld(ItemHeight), Kit.Vfx.Chest, args);
        }

        // Things that vanish or shrink next to the player went into the bag; new ones came out of it.
        private void WatchDrops()
        {
            _drops.Begin();
            var drops = Kit.Game.Gear.Drops;
            for (var i = 0; i < drops.Count; i++)
            {
                var drop = drops[i];
                if (drop.SceneId != Scene.Id)
                {
                    continue;
                }

                var isNew = !_drops.TryGet(drop.Id, out _);
                var memo = _drops.Use(drop.Id);
                memo.Place = drop.Position;
                if (isNew && _isSettled && IsNear(drop.Position, DropReach))
                {
                    Kit.Vfx.Emit(VfxEvents.Drop, null, null, Kit.Vfx.Chest, drop.Position.ToWorld(ItemHeight), VfxArgs.Default);
                }
                else if (!isNew && drop.Item.Quantity < memo.Quantity && IsNear(drop.Position, PickupReach))
                {
                    Pick(drop.Position);
                }

                memo.Quantity = drop.Item.Quantity;
            }

            _drops.End();
            _isSettled = true;
        }

        private bool IsNear(Vector2 place, float reach)
        {
            return Kit.Game.Flyers.Local != null && (place - Kit.LocalPosition).sqrMagnitude < reach * reach;
        }

        private void HandleDropGone(Memo memo)
        {
            if (IsNear(memo.Place, PickupReach))
            {
                Pick(memo.Place);
            }
        }

        private void HandleNodeTaken(NodeTakenEvent e)
        {
            if (Scene != null && e.Node.Definition.Kind == NodeLook.LooseKind && IsLocal(e.Player))
            {
                Pick(e.Node.Position);
            }
        }

        private void HandleCacheUsed(CacheUsedEvent e)
        {
            if (Scene != null && IsLocal(e.Player))
            {
                Gain(InteractionKinds.Cache);
            }
        }

        private void HandleDashed(PlayerDashedEvent e)
        {
            if (Scene == null || !Kit.Game.Flyers.TryGet(e.Player, out var flyer))
            {
                return;
            }

            var place = flyer.Position;
            var effects = Kit.Settings.Effects;
            if (!Kit.Effects.TryPlay(effects.Dash, place.ToWorld(NozzleHeight), -e.Direction, effects.Seconds))
            {
                Kit.Vfx.Emit(VfxEvents.Dash, null, null, (place + e.Direction * 0.2f).ToWorld(NozzleHeight),
                    (place - e.Direction * 0.3f).ToWorld(NozzleHeight), VfxArgs.Default);
                LeaveGhost(place);
                if (_suits.TryGet(e.Player, out var suit))
                {
                    suit.GhostLeft = GhostSeconds;
                }
            }
        }

        private void HandleHit(PlayerHitEvent e)
        {
            if (Scene == null || e.Hit.OxygenDamage <= 0f || !Kit.Game.Flyers.TryGet(e.Player, out var flyer))
            {
                return;
            }

            var way = e.Hit.PushVelocity.sqrMagnitude > 0f ? e.Hit.PushVelocity.normalized : -flyer.Facing;
            var isHeavy = e.Hit.OxygenDamage >= HeavyDamage && IsLocal(e.Player);
            var effects = Kit.Settings.Effects;
            Kit.Effects.TryPlay(effects.Hit, flyer.Position.ToWorld(ChestHeight), Vector2.zero, effects.Seconds);
            Kit.Vfx.Emit(VfxEvents.PlayerHit, null, isHeavy ? Heavy : Light, (flyer.Position - way * 0.5f).ToWorld(ChestHeight),
                flyer.Position.ToWorld(ChestHeight), VfxArgs.Default);
            if (_suits.TryGet(e.Player, out var suit))
            {
                suit.HitWay = way;
                suit.LeakLeft = LeakSeconds;
            }
        }

        private bool IsLocal(PlayerId player)
        {
            var local = Kit.Game.Flyers.Local;
            return local != null && local.Owner == player;
        }

        private sealed class Suit
        {
            public readonly JetFlame Jet = new();
            public Vector2 HitWay;
            public float LeakLeft;
            public float GhostLeft;
        }

        private sealed class Memo
        {
            public Vector2 Place;
            public int Quantity;
        }
    }
}

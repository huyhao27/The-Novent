using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Short bursts for things that just happened. Each has a prefab slot in the settings; the built-in
    /// sparks play while it is empty.
    /// </summary>
    public sealed class ImpactView : TripView
    {
        private const float BurstHeight = 0.35f;
        private const float SmokeSeconds = 0.03f;

        private float _untilSmoke;

        public ImpactView(TripViewKit kit)
            : base(kit)
        {
            EventBus<NodeTakenEvent>.Subscribe(HandleNodeTaken);
            EventBus<CreatureHitEvent>.Subscribe(HandleCreatureHit);
            EventBus<CreatureDiedEvent>.Subscribe(HandleCreatureDied);
            EventBus<CreatureCapturedEvent>.Subscribe(HandleCaptured);
            EventBus<PlayerDashedEvent>.Subscribe(HandleDashed);
            EventBus<PlayerHitEvent>.Subscribe(HandlePlayerHit);
            EventBus<BossDefeatedEvent>.Subscribe(HandleBossDefeated);
        }

        public override void Refresh(in TripFrame frame)
        {
            _untilSmoke -= frame.DeltaTime;
            if (_untilSmoke > 0f)
            {
                return;
            }
            _untilSmoke = SmokeSeconds;
            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count; i++)
            {
                if (flyers[i].State == FlyerState.Dashing)
                {
                    Kit.Sparks.Emit(flyers[i].Position.ToWorld(BurstHeight), Vector3.zero, 0.16f, 0.3f, Kit.Settings.Colors.Thruster);
                }
            }
        }

        public override void Dispose()
        {
            EventBus<NodeTakenEvent>.Unsubscribe(HandleNodeTaken);
            EventBus<CreatureHitEvent>.Unsubscribe(HandleCreatureHit);
            EventBus<CreatureDiedEvent>.Unsubscribe(HandleCreatureDied);
            EventBus<CreatureCapturedEvent>.Unsubscribe(HandleCaptured);
            EventBus<PlayerDashedEvent>.Unsubscribe(HandleDashed);
            EventBus<PlayerHitEvent>.Unsubscribe(HandlePlayerHit);
            EventBus<BossDefeatedEvent>.Unsubscribe(HandleBossDefeated);
        }

        private void HandleNodeTaken(NodeTakenEvent e)
        {
            if (e.Node.Definition.Kind == NodeLook.MinedKind)
            {
                Burst(Kit.Settings.Effects.NodeBroken, e.Node.Position, 14, 2.4f, 0.09f, 0.5f, Kit.Settings.Colors.Shard);
            }
        }

        private void HandleCreatureHit(CreatureHitEvent e)
        {
            Burst(Kit.Settings.Effects.Hit, e.Position, 5, 2.5f, 0.07f, 0.25f, Color.white);
        }

        private void HandleCreatureDied(CreatureDiedEvent e)
        {
            Burst(Kit.Settings.Effects.CreatureDied, e.Position, 16, 2f, 0.1f, 0.6f, Kit.Settings.Colors.Shard);
        }

        private void HandleCaptured(CreatureCapturedEvent e)
        {
            Burst(Kit.Settings.Effects.CreatureCaptured, e.Position, 16, 1.6f, 0.08f, 0.6f, Kit.Settings.Colors.Beacon);
        }

        private void HandleBossDefeated(BossDefeatedEvent e)
        {
            Burst(Kit.Settings.Effects.CreatureDied, e.Position, 60, 5f, 0.16f, 1.2f, Kit.Settings.Colors.Danger);
            Kit.Game.Camera.Shake(Kit.Settings.Combat.BossPhaseShake, Kit.Settings.Combat.BossPhaseShakeSeconds);
        }

        private void HandleDashed(PlayerDashedEvent e)
        {
            if (Scene == null || !Kit.Game.Flyers.TryGet(e.Player, out var flyer))
            {
                return;
            }
            var place = flyer.Position.ToWorld(BurstHeight);
            var effects = Kit.Settings.Effects;
            if (!Kit.Effects.TryPlay(effects.Dash, place, -e.Direction, effects.Seconds))
            {
                Kit.Sparks.Spray(place, -e.Direction, 7, 3f, 0.1f, 0.35f, Kit.Settings.Colors.Thruster);
            }
        }

        private void HandlePlayerHit(PlayerHitEvent e)
        {
            if (Scene == null || !Kit.Game.Flyers.TryGet(e.Player, out var flyer))
            {
                return;
            }
            Burst(Kit.Settings.Effects.Hit, flyer.Position, 8, 2.5f, 0.08f, 0.3f, Kit.Settings.Colors.Danger);
            if (IsLocal(e.Player))
            {
                Kit.Game.Camera.Shake(Kit.Settings.Combat.HitShake, Kit.Settings.Combat.HitShakeSeconds);
            }
        }

        private bool IsLocal(PlayerId player)
        {
            return Kit.Game.Flyers.Local != null && Kit.Game.Flyers.Local.Owner == player;
        }

        private void Burst(GameObject prefab, Vector2 position, int count, float speed, float size, float seconds, Color color)
        {
            if (Scene == null)
            {
                return;
            }
            var place = position.ToWorld(BurstHeight);
            if (!Kit.Effects.TryPlay(prefab, place, Vector2.zero, Kit.Settings.Effects.Seconds))
            {
                Kit.Sparks.Burst(place, count, speed, size, seconds, color);
            }
        }
    }
}

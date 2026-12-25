using Novent.Core.Events;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A mined out node flies apart.</summary>
    public sealed class NodeBreakView : TripView
    {
        private static readonly Vector2 s_plainSize = new Vector2(1f, 1f);

        private readonly ShardField _shards;

        public NodeBreakView(TripViewKit kit)
            : base(kit)
        {
            _shards = new ShardField(new NodeBreakNumbers(kit.Game.Content));
            EventBus<NodeTakenEvent>.Subscribe(HandleNodeTaken);
        }

        public override void Refresh(in TripFrame frame)
        {
            _shards.Step(frame.DeltaTime, Kit.Comfort.IsMotionReduced);
            _shards.Draw(Kit.Shapes, Kit.Comfort.IsMotionReduced, !Kit.Comfort.IsFlickerReduced);
        }

        public override void Dispose()
        {
            EventBus<NodeTakenEvent>.Unsubscribe(HandleNodeTaken);
        }

        protected override void OnLeave()
        {
            _shards.Clear();
        }

        private void HandleNodeTaken(NodeTakenEvent e)
        {
            if (Scene == null || e.Node.Definition.Kind != NodeLook.MinedKind)
            {
                return;
            }

            var effects = Kit.Settings.Effects;
            var ground = e.Node.Position.ToWorld();
            if (Kit.Effects.TryPlay(effects.NodeBroken, ground, Vector2.zero, effects.Seconds))
            {
                return;
            }

            var size = Kit.TryGetArt(e.Node.Definition.Id, VisualStates.Default, out var art) && art.Sprite != null
                ? (Vector2)art.Sprite.bounds.size
                : s_plainSize;
            var away = Kit.Game.Flyers.TryGet(e.Player, out var flyer)
                ? ScreenPen.ToScreen((e.Node.Position - flyer.Position).ToWorld()).normalized
                : Vector2.zero;
            _shards.Break(StableHash.Seed(e.Node.Id), e.Node.Position.ToWorld(size.y / 2f / IsoView.Squash), size, away, Kit.Settings.Colors.Shard);
        }
    }
}

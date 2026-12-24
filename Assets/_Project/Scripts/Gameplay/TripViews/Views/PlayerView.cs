using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The crew: bodies, tool in hand, thruster plume and the ring that tells players apart.</summary>
    public sealed class PlayerView : TripView
    {
        private const float RingRadius = 0.42f;
        private const float RingWidth = 0.05f;
        private const float RingAlpha = 0.7f;
        private const float PlumeHeight = 0.45f;
        private const float PlumeAlpha = 0.75f;

        // The aim pose stays this long after a shot, so single shots do not flicker between poses.
        private const float AimSeconds = 0.4f;

        private readonly LiveViews<PlayerId, ICharacterVisual> _bodies;
        private float _aimLeft;

        public PlayerView(TripViewKit kit)
            : base(kit)
        {
            _bodies = new LiveViews<PlayerId, ICharacterVisual>(Create, body => body.Release());
        }

        public override void Refresh(in TripFrame frame)
        {
            _bodies.Begin();
            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count; i++)
            {
                Draw(flyers[i], i, frame);
            }
            _bodies.End();
        }

        protected override void OnLeave()
        {
            _bodies.Clear();
        }

        private void Draw(IFlyer flyer, int seat, in TripFrame frame)
        {
            var isLocal = flyer == Kit.Game.Flyers.Local;
            // Only the local belt is known here; the others' tools come with the network layer.
            var belt = isLocal ? Kit.Game.Gear.Belt : null;
            if (isLocal)
            {
                var isBusy = belt != null && (belt.IsBeamActive || belt.CooldownRatio > 0f);
                _aimLeft = isBusy ? AimSeconds : _aimLeft - frame.DeltaTime;
            }
            var body = _bodies.Use(flyer.Owner);
            var position = Vector2.LerpUnclamped(flyer.PreviousPosition, flyer.Position, frame.Alpha);
            var speed = flyer.Velocity.magnitude;
            var aim = belt != null ? belt.Aim : flyer.Facing;

            body.SetPosition(position);
            body.SetFacing(flyer.Facing);
            body.SetAim(aim);
            body.SetPose(PlayerLook.PoseOf(flyer.State, speed, isLocal && _aimLeft > 0f, Kit.Settings.Motion.IdleSpeed));
            body.SetHeldTool(belt?.ActiveToolId);
            body.SetVisible(PlayerLook.IsShown(flyer.IsInvulnerable, frame.Time));

            var ring = AccentOf(seat);
            ring.a = RingAlpha;
            Kit.Shapes.AddGroundRing(position, RingRadius, RingWidth, ring);
            DrawPlume(position, flyer.Velocity, speed, flyer.State == FlyerState.Dashing);
            if (isLocal)
            {
                Kit.Muzzle = body.ToolSocket.position + aim.ToWorld() * Kit.Settings.Combat.ToolLength;
            }
        }

        private void DrawPlume(Vector2 position, Vector2 velocity, float speed, bool isDashing)
        {
            var motion = Kit.Settings.Motion;
            if (speed <= motion.IdleSpeed)
            {
                return;
            }
            var length = Mathf.Min(1f, speed / motion.PlumeSpeed) * motion.PlumeLength * (isDashing ? motion.DashPlumeScale : 1f);
            var back = -velocity / speed;
            var from = (position + back * RingRadius / 2f).ToWorld(PlumeHeight);
            var color = Kit.Settings.Colors.Thruster;
            color.a = PlumeAlpha;
            Kit.Shapes.AddLine(from, from + back.ToWorld() * length, motion.PlumeWidth, 0f, color, new Color(color.r, color.g, color.b, 0f));
        }

        private ICharacterVisual Create(PlayerId player)
        {
            var flyers = Kit.Game.Flyers.All;
            var seat = 0;
            while (seat < flyers.Count - 1 && flyers[seat].Owner != player)
            {
                seat++;
            }
            var characterId = Services.TryGet<ICharacterChoice>(out var choice)
                ? player == Kit.Game.Flyers.Local?.Owner ? choice.LocalCharacterId : choice.OtherCharacterId
                : seat % 2 == 0 ? VisualIds.CharacterViet : VisualIds.CharacterNiamh;
            return Kit.Game.Factory.CreateCharacter(Kit.Root, characterId, AccentOf(seat));
        }

        private Color AccentOf(int seat)
        {
            var colors = Kit.Settings.Colors.Players;
            return colors.Length == 0 ? Color.white : colors[seat % colors.Length];
        }
    }
}

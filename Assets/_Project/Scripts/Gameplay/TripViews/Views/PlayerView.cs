using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The crew: bodies, tool in hand and the ring that tells players apart.</summary>
    public sealed class PlayerView : TripView
    {
        private const float RingRadius = 0.42f;
        private const float RingWidth = 0.05f;
        private const float RingAlpha = 0.7f;

        // The aim pose stays this long after a shot, so single shots do not flicker between poses.
        private const float AimSeconds = 0.4f;

        private const int StunPoints = 24;
        private const float StunRadius = 1.2f;
        private const float StunHeight = 1.25f;
        private const float StunWidth = 0.037f;
        private static readonly Vector2 s_stunDash = new Vector2(0.074f, 0.056f);

        private readonly Vector3[] _stunRing = new Vector3[StunPoints];
        private readonly LiveViews<PlayerId, ICharacterVisual> _bodies;
        private float _aimLeft;
        private string _toolId;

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
            _toolId = null;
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
            Hold(body, belt?.ActiveToolId);
            body.SetVisible(PlayerLook.IsShown(flyer.IsInvulnerable && !Kit.Comfort.IsFlickerReduced, frame.Time));

            var ring = AccentOf(seat);
            ring.a = RingAlpha;
            Kit.Shapes.AddGroundRing(position, RingRadius, RingWidth, ring);
            if (flyer.State == FlyerState.Stunned)
            {
                DrawStun(position, flyer.Radius * StunRadius);
            }

            if (isLocal)
            {
                Kit.Muzzle = body.ToolSocket.position + aim.ToWorld() * Kit.Settings.Combat.ToolLength;
            }
        }

        private void DrawStun(Vector2 position, float radius)
        {
            for (var i = 0; i < StunPoints; i++)
            {
                var angle = i * Mathf.PI * 2f / StunPoints;
                _stunRing[i] = (position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius).ToWorld(StunHeight);
            }

            DashedLine.Add(Kit.Shapes, _stunRing, StunPoints, true, s_stunDash, StunWidth, Kit.Settings.Colors.Cable);
        }

        // Only the local player's tool is known, so one id is enough to notice a new one.
        private void Hold(ICharacterVisual body, string toolId)
        {
            body.SetHeldTool(toolId);
            if (toolId != null && toolId != _toolId)
            {
                _toolId = toolId;
                BrightSprite.Lift(body.Root);
            }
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
            var body = Kit.Game.Factory.CreateCharacter(Kit.Root, characterId, AccentOf(seat));
            BrightSprite.Lift(body.Root);
            return body;
        }

        private Color AccentOf(int seat)
        {
            var colors = Kit.Settings.Colors.Players;
            return colors.Length == 0 ? Color.white : colors[seat % colors.Length];
        }
    }
}

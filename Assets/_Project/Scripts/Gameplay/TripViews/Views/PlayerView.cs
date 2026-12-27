using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Equipment;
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

        // The tool stays up this long after a shot, so single shots do not make it nod.
        private const float AimSeconds = 0.2f;

        private const int StunPoints = 24;
        private const float StunRadius = 1.2f;
        private const float StunHeight = 1.25f;
        private const float StunWidth = 0.037f;
        private static readonly Vector2 s_stunDash = new Vector2(0.074f, 0.056f);

        private readonly Vector3[] _stunRing = new Vector3[StunPoints];
        private readonly LiveViews<PlayerId, ICharacterVisual> _bodies;
        private readonly Dictionary<PlayerId, DashTrail> _trails = new();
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
            _trails.Clear();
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
            body.SetAim(aim, isLocal && _aimLeft > 0f);
            body.SetPose(PlayerLook.PoseOf(flyer.State, speed));
            body.SetHeldTool(belt?.ActiveToolId, LevelOf(belt?.ActiveToolId));
            LeaveGhosts(flyer, body, seat, frame.DeltaTime);
            body.SetVisible(PlayerLook.IsShown(flyer.IsInvulnerable && !Kit.Comfort.IsFlickerReduced, frame.Time));
            body.SetAlpha(flyer.IsInvulnerable && Kit.Comfort.IsFlickerReduced ? PlayerLook.SafeAlpha : 1f);

            var ring = AccentOf(seat);
            ring.a = RingAlpha;
            Kit.Shapes.AddGroundRing(position, RingRadius, RingWidth, ring);
            if (flyer.State == FlyerState.Stunned)
            {
                DrawStun(position, flyer.Radius * StunRadius);
            }

            if (isLocal)
            {
                Kit.Muzzle = body.ToolTip;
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

        // One where the dash starts and one a moment later.
        private void LeaveGhosts(IFlyer flyer, ICharacterVisual body, int seat, float deltaTime)
        {
            _trails.TryGetValue(flyer.Owner, out var trail);
            if (trail.Step(flyer.State == FlyerState.Dashing, deltaTime) && !Kit.Comfort.IsMotionReduced)
            {
                body.LeaveGhost(AccentOf(seat));
            }
            _trails[flyer.Owner] = trail;
        }

        private static int LevelOf(string toolId)
        {
            return toolId != null && Services.TryGet<IEquipment>(out var equipment) ? equipment.LevelOf(toolId) : 0;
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

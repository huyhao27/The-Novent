using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Shared.Flow;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The crew: bodies, tool in hand.</summary>
    public sealed class PlayerView : TripView
    {
        // The tool stays up this long after a shot, so single shots do not make it nod.
        private const float SinkDepth = 2f;
        private const float AimSeconds = 0.2f;

        private const int StunPoints = 24;
        private const float StunRadius = 1.2f;
        private const float StunHeight = 1.25f;
        private const float StunWidth = 0.037f;
        private static readonly Vector2 s_stunDash = new Vector2(0.074f, 0.056f);

        private readonly Vector3[] _stunRing = new Vector3[StunPoints];
        private readonly LiveViews<(PlayerId Player, string Character), ICharacterVisual> _bodies;
        private readonly Dictionary<PlayerId, DashTrail> _trails = new();
        private readonly INetSession _session;
        private readonly ICharacterChoice _choice;
        private float _aimLeft;

        public PlayerView(TripViewKit kit)
            : base(kit)
        {
            Services.TryGet(out _session);
            Services.TryGet(out _choice);
            _bodies = new LiveViews<(PlayerId Player, string Character), ICharacterVisual>(Create, body => body.Release());
        }

        public override void Refresh(in TripFrame frame)
        {
            _bodies.Begin();
            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count; i++)
            {
                if ((!flyers[i].UsesHostOxygen || flyers[i].IsOutside) && Kit.Game.Expedition.IsFlying(flyers[i].Owner))
                {
                    Draw(flyers[i], SeatIndex(flyers[i].Owner, i), frame);
                }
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
            var remote = flyer as IRemoteBody;
            var belt = isLocal ? Kit.Game.Gear.Belt : null;
            if (isLocal)
            {
                var isBusy = belt != null && (belt.IsBeamActive || belt.CooldownRatio > 0f);
                _aimLeft = isBusy ? AimSeconds : _aimLeft - frame.DeltaTime;
            }
            var character = remote?.CharacterId ?? CharacterRoster.OfPlayer(_session, _choice, flyer.Owner);
            var body = _bodies.Use((flyer.Owner, character));
            var position = Vector2.LerpUnclamped(flyer.PreviousPosition, flyer.Position, frame.Alpha);
            var speed = flyer.Velocity.magnitude;
            var aim = belt?.Aim ?? remote?.Aim ?? flyer.Facing;
            var tool = isLocal ? belt?.ActiveToolId : string.IsNullOrEmpty(remote?.ToolId) ? null : remote.ToolId;

            var sink = isLocal && TripCut.Playing is { } cut ? cut.Sink : 0f;
            // Under the floor the painted deck hides them.
            body.SetPosition(position, -SinkDepth * sink);
            body.SetFacing(flyer.Facing);
            body.SetAim(aim, isLocal ? _aimLeft > 0f : remote?.IsAiming ?? false);
            body.SetPose(PlayerLook.PoseOf(flyer.State, speed, PlayerLook.IsSuffocating(flyer)));
            body.SetHeldTool(flyer.IsSuffocating ? null : tool, isLocal ? LevelOf(tool) : remote?.ToolLevel ?? 0);
            LeaveGhosts(flyer, body, seat, frame.DeltaTime);
            var showsProtection = flyer.IsInvulnerable && !flyer.IsSuffocating;
            body.SetVisible(PlayerLook.IsShown(showsProtection && !Kit.IsSteady, frame.Time));
            body.SetAlpha(showsProtection && Kit.IsSteady ? PlayerLook.SafeAlpha : 1f);

            if (Kit.ActorShadows.IsOn && Kit.Comfort.HasLights && sink <= 0f &&
                frame.Window.Contains(position, 0.5f, flyer.Radius))
            {
                Kit.ActorShadows.Add(flyer, body.Root, body, position, 0f, flyer.Radius, 0f);
            }

            if (flyer.State == FlyerState.Stunned)
            {
                DrawStun(position, flyer.Radius * StunRadius);
            }

            if (flyer.IsSuffocating && !isLocal)
            {
                var marker = position.ToWorld(StunHeight);
                var halfWidth = IsoView.Right * flyer.Radius;
                Kit.Shapes.AddTopLine(marker - halfWidth, marker + halfWidth, StunWidth, Kit.Settings.Colors.Danger);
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

        // The seat, so every machine gives a player the same color; the draw order alone when unseated.
        private int SeatIndex(PlayerId player, int index)
        {
            var seat = (_session as ISeats)?.SeatOf(player) ?? 0;
            return seat > 0 ? seat - 1 : index;
        }

        private static int LevelOf(string toolId)
        {
            return toolId != null && Services.TryGet<IEquipment>(out var equipment) ? equipment.LevelOf(toolId) : 0;
        }

        private ICharacterVisual Create((PlayerId Player, string Character) key)
        {
            var flyers = Kit.Game.Flyers.All;
            var index = 0;
            while (index < flyers.Count - 1 && flyers[index].Owner != key.Player)
            {
                index++;
            }
            var seat = SeatIndex(key.Player, index);
            var body = Kit.Game.Factory.CreateCharacter(Kit.Root, key.Character, AccentOf(seat));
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

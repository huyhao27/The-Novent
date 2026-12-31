using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// A room's name and state near its door, plus the existing guidance markers.
    /// </summary>
    public sealed class RoomSign
    {
        private const string TargetArt = "UI_RoomSign_Target";

        // By RoomState.
        private static readonly string[] s_badgeArt = { null, "UI_RoomSign_Broken", "UI_RoomSign_Ready", "UI_RoomSign_Locked" };

        private readonly string _roomId;
        private readonly Vector2 _center;
        private readonly Vector2 _backWall;
        private readonly Vector2 _spot;
        private readonly float _reachAside;
        private readonly float _wallHeight;
        private readonly StationViewsSettings _settings;
        private readonly IGameText _text;
        private readonly IWorldLabel _name;
        private readonly ISpriteView _badge;
        private readonly ISpriteView _arrow;
        private RoomStatus _status;
        private bool _isHinted;

        public RoomSign(StationSpace space, StationSpot spot, float wallHeight, IWorldMarkers markers, IGameText text, IVisualFactory factory,
            StationViewsSettings settings, Transform parent)
        {
            _roomId = space.Id;
            _center = space.Plan.Center;
            _backWall = _center + IsoView.PlaneAway * Reach(space.Rim, _center, IsoView.PlaneAway);
            _reachAside = Reach(space.Rim, _center, IsoView.PlaneRight);
            _spot = spot.Position;
            _wallHeight = wallHeight;
            _settings = settings;
            _text = text;
            _name = markers.CreateLabel(parent, settings.SignSize, hasPlate: true);
            _name.SetColor(settings.SignColor);
            _badge = factory.CreateSprite(parent);
            _arrow = factory.CreateSprite(parent);
            _arrow.Show(TargetArt, VisualStates.Default);
            ActorLayer.Lift(_arrow.Root);
        }

        public string RoomId => _roomId;

        public bool IsHinted => _isHinted;

        public void SetStatus(in RoomStatus status, bool isHinted)
        {
            _status = status;
            if (status.State != RoomState.Working)
            {
                _badge.Show(s_badgeArt[(int)status.State], VisualStates.Default);
                ActorLayer.Lift(_badge.Root);
            }

            _isHinted = isHinted;
            var name = _text.Get("stationviews.name." + _roomId);
            if (status.State != RoomState.Working)
            {
                var color = ColorUtility.ToHtmlStringRGB(_settings.StateColors[(int)status.State]);
                name += $"\n<size={WorldLabel.FontPixels * 3 / 4}><color=#{color}>{_text.Get(status.Note)}</color></size>";
            }

            _name.SetText(name);
        }

        public void Hide()
        {
            _name.SetVisible(false);
            _arrow.SetVisible(false);
            _badge.SetVisible(false);
        }

        /// <param name="window">Names stay on it, clear of the bar at its top.</param>
        /// <param name="taken">Where the name of the walker's own room is on screen; the others keep off it.</param>
        /// <param name="roofHeight">Of this room, seen from where the walker is.</param>
        /// <param name="isWalkerAtSpot">The prompt is up, so the arrow has done its work.</param>
        public void Refresh(in ViewWindow window, ref Vector2? taken, float time, bool isWalkerHere,
            bool isWalkerAtSpot, bool isNamed, Vector2? door, float roofHeight)
        {
            var place = isWalkerHere ? _backWall : _center;
            var height = (isWalkerHere ? _wallHeight : roofHeight) + _settings.SignHeight;
            _name.SetVisible(isNamed);
            if (isNamed)
            {
                var namePlace = door ?? place;
                var nameHeight = door.HasValue ? _wallHeight + _settings.SignHeight : height;
                Keep(window, isWalkerHere && !door.HasValue, ref taken, ref namePlace, ref nameHeight);
                _name.SetPosition(namePlace, nameHeight + _settings.NoteGap * 0.5f);
                if (!door.HasValue || !isWalkerHere)
                {
                    place = namePlace;
                    height = nameHeight;
                }
            }
            var hasArrow = _isHinted && !isWalkerAtSpot;
            _arrow.SetVisible(hasArrow);
            if (hasArrow)
            {
                var bob = Mathf.Sin(time * _settings.HintBob.y) * _settings.HintBob.x;
                Put(_arrow, isWalkerHere ? _spot : place,
                    (isWalkerHere ? _settings.SignHeight : height + _settings.NoteGap) + _settings.NoteGap * 1.5f + bob);
            }

            var hasBadge = !isWalkerHere && !_isHinted && !isNamed && _status.State != RoomState.Working;
            _badge.SetVisible(hasBadge);
            if (hasBadge)
            {
                Put(_badge, _center, roofHeight);
            }
        }

        private static void Put(ISpriteView sprite, Vector2 plane, float height)
        {
            var at = MarkerPlacement.InFront(plane, height);
            sprite.SetPosition(at.ToPlane(), at.y);
        }

        // Moves a name that would be cut off. In the room itself it goes beside the walls, off the furniture.
        private void Keep(in ViewWindow window, bool isWalkerHere, ref Vector2? taken, ref Vector2 place, ref float height)
        {
            var offset = IsoView.ToScreen(place - window.Focus, height);
            var top = TopOf(window, _settings.HudShare);
            var kept = offset;
            if (isWalkerHere && offset.y > top)
            {
                kept.x = IsoView.ToScreen(_center - window.Focus).x - _reachAside - _settings.SignMargin / 2f;
            }

            kept.x = Mathf.Clamp(kept.x, _settings.SignMargin - window.HalfView.x, window.HalfView.x - _settings.SignMargin);
            if (kept.x + _settings.SignMargin > window.HalfView.x * _settings.CardStart)
            {
                top = TopOf(window, _settings.CardShare);
            }

            kept.y = Mathf.Clamp(kept.y, _settings.SignMargin / 2f - window.HalfView.y, top);
            if (isWalkerHere)
            {
                taken = kept;
            }
            else if (taken is Vector2 other && Mathf.Abs(kept.x - other.x) < _settings.SignMargin * 2f &&
                Mathf.Abs(kept.y - other.y) < _settings.NoteGap * 4f)
            {
                kept.y = other.y - _settings.NoteGap * 4f;
            }

            place += IsoView.PlaneRight * (kept.x - offset.x);
            height += (kept.y - offset.y) / IsoView.Squash;
        }

        private float TopOf(in ViewWindow window, float share)
        {
            return window.HalfView.y * (1f - share) - _settings.NoteGap * 2f;
        }

        private static float Reach(SpaceOutline rim, Vector2 center, Vector2 way)
        {
            var reach = 0f;
            foreach (var corner in rim.Points)
            {
                reach = Mathf.Max(reach, Vector2.Dot(corner - center, way));
            }
            return reach;
        }
    }
}

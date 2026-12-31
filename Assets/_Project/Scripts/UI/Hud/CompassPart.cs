using Novent.Core;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.UI.Menu;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>One return marker near the local flyer, using the nearest known exit.</summary>
    public sealed class CompassPart : HudPart
    {
        private const float DoorHideDistance = 6f;

        [SerializeField] private RectTransform _area;
        [SerializeField] private EdgeArrow _home;
        [SerializeField] private EdgeArrow[] _beacons;
        [SerializeField] private CanvasGroup _returnMarker;
        [SerializeField] private RectTransform _pointer;
        [SerializeField] private ThemedImage _arrow;
        [SerializeField] private ThemedImage _icon;
        [SerializeField] private RectTransform[] _obstacles;

        private ITripMap _map;
        private IFlyers _flyers;
        private IGear _gear;
        private PanelService _panels;
        private UiSettings _preferences;
        private OxygenReader _oxygen;
        private Shown<int> _shownArt;

        internal RectTransform[] Obstacles => _obstacles;

        internal RectTransform VisibleMarker => _returnMarker != null && _returnMarker.gameObject.activeInHierarchy
            ? (RectTransform)_returnMarker.transform : null;

        protected override void OnBegin()
        {
            _map = Services.Get<ITripMap>();
            _flyers = Services.Get<IFlyers>();
            _gear = Services.Get<IGear>();
            _panels = Services.Get<PanelService>();
            Services.TryGet(out _preferences);
            _oxygen ??= new OxygenReader(Settings);
            _shownArt.Forget();
            // Retire the arrows still wired in older prefabs.
            SetActive(_home, false);
            if (_beacons != null)
            {
                foreach (var beacon in _beacons)
                {
                    SetActive(beacon, false);
                }
            }
            SetActive(_returnMarker, false);
        }

        public override void Refresh(float deltaTime)
        {
            var flyer = _flyers.Local;
            var belt = _gear.Belt;
            if (_returnMarker == null || _panels.Top != null || flyer == null
                || !TryFindReturn(_map.Current, flyer, _oxygen.LevelOf(flyer), belt?.BeamTargetId != null,
                    out var target, out var isBeacon)
                || !ScreenAnchor.TryProject(_area, target, 0f, out var end)
                || GuidancePlacement.IsVisible(_area.rect, end)
                || !ScreenAnchor.TryProject(_area, flyer.Position, 0f, out var feet)
                || !ScreenAnchor.TryProject(_area, flyer.Position, 0.6f, out var origin))
            {
                SetActive(_returnMarker, false);
                return;
            }

            var level = (int)_oxygen.LevelOf(flyer);
            var color = level == 1 ? "Orange" : level == 2 ? "Yellow" : "Red";
            var isSteady = _preferences != null && (_preferences.IsMotionReduced || _preferences.IsFlickerReduced);
            var scale = isSteady ? 1f + 0.15f * (level - 1) : 1f;
            var direction = (end - feet).normalized;
            if (_shownArt.Changes(isBeacon ? -level : level))
            {
                _arrow.SetSprite("Return_Arrow_" + color);
                _icon.SetSprite((isBeacon ? "Return_Beacon_" : "Return_Gate_") + color);
            }
            var marker = (RectTransform)_returnMarker.transform;
            marker.localScale = Vector3.one * scale;
            marker.localPosition = GuidancePlacement.Place(_area, origin, direction, 70f, 44f * scale, _obstacles);
            _pointer.localRotation = GuidancePlacement.Rotation(direction);
            _returnMarker.alpha = isSteady ? 1f : 0.8f + 0.2f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI * level);
            SetActive(_returnMarker, true);
        }

        public static bool TryFindReturn(MapScene scene, IFlyer flyer, OxygenLevel level, bool isHolding,
            out Vector2 target, out bool isBeacon)
        {
            target = default;
            isBeacon = false;
            if (scene == null || scene.Id == SceneIds.Cinder || level == OxygenLevel.Fine
                || flyer.Oxygen <= 0f || isHolding)
            {
                return false;
            }

            target = scene.AirlockPoint ?? scene.Spawn;
            var distance = (target - flyer.Position).sqrMagnitude;
            foreach (var beacon in scene.Beacons)
            {
                var candidate = (beacon.Position - flyer.Position).sqrMagnitude;
                if (beacon.IsKnown && beacon.IsActive && candidate < distance)
                {
                    target = beacon.Position;
                    distance = candidate;
                    isBeacon = true;
                }
            }
            return isBeacon || !scene.AirlockPoint.HasValue || distance > DoorHideDistance * DoorHideDistance;
        }
    }
}

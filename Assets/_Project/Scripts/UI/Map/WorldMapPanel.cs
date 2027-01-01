using System.Collections.Generic;
using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.UI.Hud;
using Novent.UI.Menu;
using Novent.UI.Screens;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Map
{
    /// <summary>
    /// The whole map with a legend of what is on it. Takes no input: the player keeps flying, and time
    /// keeps running. Only the wheel, the arrows and the left button work the map while it is open.
    /// </summary>
    public sealed class WorldMapPanel : Panel
    {
        private static readonly MapSign[] s_legend =
        {
            MapSign.Home, MapSign.Entrance, MapSign.BeaconOn, MapSign.BeaconOff, MapSign.Cache, MapSign.NookOpen, MapSign.NookClosed,
            MapSign.Container, MapSign.Ore
        };

        [SerializeField] private HudConfig _config;
        [SerializeField] private MapView _view;
        [SerializeField] private UiItemList _legend;
        [SerializeField] private Button _close;
        [SerializeField] private OxygenPart _oxygen;

        private readonly List<ItemModel> _rows = new();
        private ITripMap _map;
        private IFlyers _flyers;
        private UiText _text;
        // Each place keeps its own zoom, also after closing the map.
        private readonly Dictionary<string, MapZoom> _zooms = new();
        private IGameInput _input;
        private IMapKeys _keys;
        private UiSettings _settings;
        private Vector2? _dragFrom;
        private bool _isDragBlocked;
        private float _untilRefresh;

        private void Awake()
        {
            _close.onClick.AddListener(() => Panels.Close(this));
        }

        private void LateUpdate()
        {
            if (!IsOpen)
            {
                return;
            }
            var scene = _map.Chart;
            if (scene == null)
            {
                Panels.Close(this);
                return;
            }
            // In the station there is no tank to watch and nobody on the belt to draw.
            var isOut = _map.Current != null;
            if (_oxygen != null)
            {
                _oxygen.gameObject.SetActive(isOut);
            }
            if (_oxygen != null && isOut)
            {
                _oxygen.Refresh(Time.unscaledDeltaTime);
            }
            _untilRefresh -= Time.unscaledDeltaTime;
            Zoom();
            if (_untilRefresh > 0f)
            {
                _view.FollowPlayers(isOut ? _flyers : null);
                return;
            }
            _untilRefresh = HudConfig.Of(_config).MapRefreshSeconds;
            _view.Refresh(scene, isOut ? _flyers : null);
            ShowLegend();
        }

        protected override void OnOpened()
        {
            _map = Services.Get<ITripMap>();
            _flyers = Services.Get<IFlyers>();
            _text ??= new UiText(Services.Get<IGameText>());
            Services.TryGet(out _input);
            Services.TryGet(out _settings);
            if (Services.TryGet(out _keys))
            {
                _keys.SetMapOpen(true);
            }
            _dragFrom = null;
            _view.Begin();
            if (_oxygen != null)
            {
                _oxygen.Begin();
                var tripHud = Panels.OpenPanel<TripHudPanel>();
                var tripOxygen = tripHud == null ? null : tripHud.Part<OxygenPart>();
                if (tripOxygen != null)
                {
                    _oxygen.LastCrossing = tripOxygen.LastCrossing;
                }
            }
            _untilRefresh = 0f;
        }

        protected override void OnClosed()
        {
            if (_oxygen != null)
            {
                _oxygen.End();
            }
            _keys?.SetMapOpen(false);
        }

        private void OnDestroy()
        {
            if (IsOpen && _oxygen != null)
            {
                _oxygen.End();
            }
            // The scene went away under an open map; the keys outlive it.
            _keys?.SetMapOpen(false);
        }

        private void Zoom()
        {
            var time = Time.unscaledTime;
            var id = _map.Chart.Id;
            if (!_zooms.TryGetValue(id, out var zoom))
            {
                _zooms.Add(id, zoom = new MapZoom());
            }
            if (_input != null && _keys != null)
            {
                ReadKeys(zoom, time, _settings != null && _settings.IsMotionReduced);
            }
            _view.SetFrame(zoom.At(time));
        }

        private void ReadKeys(MapZoom zoom, float time, bool isInstant)
        {
            var size = _view.WindowSize;
            var isOver = _view.TryGetPoint(_input.PointerPosition, out var pointer);
            // Touchpads send many small steps and some wheels a big one; a notch is never more than one.
            var wheel = Mathf.Clamp(_input.Scroll, -1f, 1f);
            if (wheel != 0f && isOver)
            {
                zoom.Zoom(size, wheel, pointer, time, isInstant);
            }
            if (_keys.ZoomSteps != 0)
            {
                zoom.Zoom(size, _keys.ZoomSteps, Vector2.zero, time, isInstant);
            }
            if (_keys.IsWholePressed)
            {
                zoom.ShowWhole(time, isInstant);
            }
            if (_keys.LandmarkSteps != 0)
            {
                var place = _view.ChooseNext(_keys.LandmarkSteps);
                if (place.HasValue && zoom.Target.Zoom > 1f)
                {
                    zoom.CenterOn(size, place.Value, time, isInstant);
                }
            }
            Drag(zoom, size, isOver, pointer, time);
        }

        // Starts on the map only, but goes on when the pointer leaves it.
        private void Drag(MapZoom zoom, Vector2 size, bool isOver, Vector2 pointer, float time)
        {
            if (!_keys.IsDragHeld)
            {
                _dragFrom = null;
                _isDragBlocked = false;
                return;
            }
            if (!_dragFrom.HasValue)
            {
                _isDragBlocked |= !isOver;
            }
            else if (pointer != _dragFrom.Value)
            {
                zoom.Drag(size, pointer - _dragFrom.Value, time);
            }
            if (!_isDragBlocked)
            {
                _dragFrom = pointer;
            }
        }

        // Only what is on the map now: an entry for something unseen would give it away.
        private void ShowLegend()
        {
            _rows.Clear();
            _rows.Add(new ItemModel { Id = "you", IconId = _view.LocalMarkerId, Title = _text.Get("ui.map.legend.You") });
            foreach (var sign in s_legend)
            {
                if (IsShown(sign))
                {
                    _rows.Add(new ItemModel { Id = sign.ToString(), IconId = "map/" + sign, Title = _text.Get("ui.map.legend." + sign), Swatch = SwatchOf(sign) });
                }
            }
            if (_map.Chart.ReturnArea.HasValue)
            {
                _rows.Add(new ItemModel { Id = "corridor", Title = _text.Get("ui.map.legend.Corridor"), Swatch = ColorRole.Oxygen });
            }
            _legend.Bind(_rows);
        }

        // The colours MapMarker gives the two dots.
        private static ColorRole? SwatchOf(MapSign sign)
        {
            return sign == MapSign.Container ? ColorRole.Accent : sign == MapSign.Ore ? ColorRole.Cream : null;
        }

        private bool IsShown(MapSign sign)
        {
            foreach (var shown in _view.Signs)
            {
                if (shown.Sign == sign)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

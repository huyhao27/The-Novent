using System.Collections.Generic;
using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.UI.Hud;
using Novent.UI.Screens;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Map
{
    /// <summary>
    /// The whole map with a legend of what is on it. Has no controls and takes no input: the player
    /// keeps flying, and time keeps running.
    /// </summary>
    public sealed class WorldMapPanel : Panel
    {
        private static readonly MapSign[] s_legend =
        {
            MapSign.Home, MapSign.Entrance, MapSign.BeaconOn, MapSign.BeaconOff, MapSign.Cache, MapSign.NookOpen, MapSign.NookClosed
        };

        [SerializeField] private HudConfig _config;
        [SerializeField] private MapView _view;
        [SerializeField] private UiItemList _legend;
        [SerializeField] private Button _close;

        private readonly List<ItemModel> _rows = new();
        private ITripMap _map;
        private IFlyers _flyers;
        private UiText _text;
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
            if (_map.Current == null)
            {
                Panels.Close(this);
                return;
            }
            _untilRefresh -= Time.unscaledDeltaTime;
            if (_untilRefresh > 0f)
            {
                _view.FollowPlayers(_flyers);
                return;
            }
            _untilRefresh = HudConfig.Of(_config).MapRefreshSeconds;
            _view.Refresh(_map.Current, _flyers);
            ShowLegend();
        }

        protected override void OnOpened()
        {
            _map = Services.Get<ITripMap>();
            _flyers = Services.Get<IFlyers>();
            _text ??= new UiText(Services.Get<IGameText>());
            _view.Begin();
            _untilRefresh = 0f;
        }

        // Only what is on the map now: an entry for something unseen would give it away.
        private void ShowLegend()
        {
            _rows.Clear();
            _rows.Add(new ItemModel { Id = "you", IconId = "map/You", Title = _text.Get("ui.map.legend.You") });
            foreach (var sign in s_legend)
            {
                if (IsShown(sign))
                {
                    _rows.Add(new ItemModel { Id = sign.ToString(), IconId = "map/" + sign, Title = _text.Get("ui.map.legend." + sign) });
                }
            }
            if (_map.Current.ReturnArea.HasValue)
            {
                _rows.Add(new ItemModel { Id = "corridor", Title = _text.Get("ui.map.legend.Corridor") });
            }
            _legend.Bind(_rows);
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

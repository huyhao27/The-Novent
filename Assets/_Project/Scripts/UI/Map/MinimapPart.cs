using Novent.Core;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.UI.Hud;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>The map around the player, and the eyes that fill the world map.</summary>
    public sealed class MinimapPart : HudPart
    {
        [SerializeField] private MapView _view;

        private ITripMap _map;
        private IFlyers _flyers;
        private MapMemory _memory;
        private float _untilRefresh;

        protected override void OnBegin()
        {
            _map = Services.Get<ITripMap>();
            _flyers = Services.Get<IFlyers>();
            _memory = Services.Get<MapMemory>();
            _view.Begin();
            _untilRefresh = 0f;
        }

        public override void Refresh(float deltaTime)
        {
            var scene = _map.Current;
            SetActive(_view, scene != null);
            if (scene == null)
            {
                return;
            }
            _untilRefresh -= deltaTime;
            if (_untilRefresh > 0f)
            {
                _view.FollowPlayers(_flyers);
                return;
            }
            _untilRefresh = Settings.MapRefreshSeconds;
            _memory.Look(scene, _flyers.All);
            _view.Refresh(scene, _flyers);
        }
    }
}

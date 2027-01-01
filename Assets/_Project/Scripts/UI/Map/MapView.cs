using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>
    /// Draws a map scene into a content rect: the whole of it, or a window that follows the player.
    /// The ground is meshed once; following only moves the content.
    /// </summary>
    public sealed class MapView : MonoBehaviour
    {
        // The arrow art points up; angles count from the right.
        private const float ArrowOffset = -90f;

        [SerializeField] private UiTheme _theme;

        [Tooltip("The window; clips the content.")]
        [SerializeField] private RectTransform _window;
        [SerializeField] private RectTransform _content;
        [SerializeField] private MapGraphic _ground;
        [SerializeField] private RectTransform _markerParent;
        [SerializeField] private MapMarker _markerPrefab;
        [SerializeField] private MapMarker _playerPrefab;

        [Tooltip("u from side to side of the window. 0 = the whole map.")]
        [SerializeField, Min(0f)] private float _span;

        private readonly MapShapes _shapes = new();
        private readonly List<MapSignModel> _signs = new();
        private readonly List<MapMarker> _markers = new();
        private readonly List<MapMarker> _players = new();
        private MapScene _scene;
        private MapProjection _projection;
        private MapMemory _memory;
        private UiText _text;
        private INetSession _session;
        private ICharacterChoice _choice;
        private readonly Sprite[] _playerIcons = new Sprite[CharacterRoster.Count];
        private Sprite _headingIcon;
        private IMapFog _fog;
        private MapFogGraphic _fogCover;
        private int _openDoors;
        private MapFrame _frame = MapFrame.Whole;
        private Vector2 _center;
        private Vector2? _chosen;

        /// <summary>Marks on the map now, for a legend.</summary>
        public IReadOnlyList<MapSignModel> Signs => _signs;

        public string LocalMarkerId => MapCharacterMarks.Icon(_session == null ? _choice?.LocalCharacterId
            : CharacterRoster.OfPlayer(_session, _choice, _session.LocalPlayer));

        /// <summary>Pixels of the window.</summary>
        public Vector2 WindowSize => _window.rect.size;

        /// <summary>Pointer in pixels from the middle of the window; false outside it.</summary>
        public bool TryGetPoint(Vector2 pointer, out Vector2 point)
        {
            // Overlay canvases take no camera here.
            var isOver = RectTransformUtility.ScreenPointToLocalPointInRectangle(_window, pointer, null, out point)
                && _window.rect.Contains(point);
            point -= _window.rect.center;
            return isOver;
        }

        /// <summary>Marks the next named place; returns where it lies on the whole map, or null when none is known.</summary>
        public Vector2? ChooseNext(int step)
        {
            _chosen = MapLandmarks.Next(_signs, _projection, _chosen, step);
            ShowSigns();
            return _chosen.HasValue ? _projection.ToMap(_chosen.Value) - _center : null;
        }

        /// <summary>Only for a view of the whole map.</summary>
        public void SetFrame(MapFrame frame)
        {
            if (frame.Zoom == _frame.Zoom && frame.Offset == _frame.Offset)
            {
                return;
            }
            _frame = frame;
            ApplyFrame();
            ShowSigns();
        }

        public void Begin()
        {
            _scene = null;
            _chosen = null;
            _text ??= new UiText(Services.Get<IGameText>());
            _memory ??= Services.Get<MapMemory>();
            Services.TryGet(out _session);
            Services.TryGet(out _choice);
            for (var i = 0; i < _playerIcons.Length; i++)
            {
                _playerIcons[i] = UiIcons.Find(_theme, MapCharacterMarks.Icon(CharacterRoster.At(i)));
            }
            _headingIcon = UiIcons.Find(_theme, "UI_Map_Heading");
            Services.TryGet(out _fog);
        }

        /// <summary>Cheap: marks and players. Rebuilds the ground when the scene or a door changed.</summary>
        public void Refresh(MapScene scene, IFlyers flyers)
        {
            var openDoors = CountOpen(scene.Doors);
            if (scene != _scene || openDoors != _openDoors)
            {
                _scene = scene;
                _openDoors = openDoors;
                Rebuild();
            }
            if (_fog != null)
            {
                if (_fogCover == null)
                {
                    _fogCover = MapFogGraphic.Under(_ground.transform);
                }
                _fogCover.Show(_fog.Of(scene), scene, _projection, _theme, _span <= 0f);
            }
            MapSigns.Collect(scene, _memory, _text, _signs, flyers?.Local?.Position);
            ShowSigns();
            FollowPlayers(flyers);
        }

        /// <summary>Every frame: arrows, and the window over the local player. Null draws nobody.</summary>
        public void FollowPlayers(IFlyers flyers)
        {
            if (_scene == null)
            {
                return;
            }
            if (flyers == null)
            {
                HideFrom(_players, 0);
                return;
            }
            var local = flyers.Local;
            for (var i = 0; i < flyers.All.Count; i++)
            {
                var flyer = flyers.All[i];
                var character = CharacterRoster.OfPlayer(_session, _choice, flyer.Owner);
                var index = CharacterRoster.IndexOf(character);
                At(_players, i, _playerPrefab).ShowPlayer(
                    _playerIcons[index], _headingIcon, CharacterRoster.AccentOf(character),
                    _projection.ToMap(flyer.Position) * _frame.Zoom,
                    _projection.AngleOf(flyer.Facing) + ArrowOffset);
            }
            HideFrom(_players, flyers.All.Count);
            if (_span > 0f && local != null)
            {
                _content.localPosition = -_projection.ToMap(local.Position);
            }
        }

        // Marks move apart with the zoom but keep their size, or they would cover what one zooms in to see.
        private void ShowSigns()
        {
            for (var i = 0; i < _signs.Count; i++)
            {
                At(_markers, i, _markerPrefab).Show(
                    _signs[i], _projection.ToMap(_signs[i].Position) * _frame.Zoom, _signs[i].Position == _chosen);
            }
            HideFrom(_markers, _signs.Count);
        }

        private void ApplyFrame()
        {
            _content.localPosition = _frame.Offset - _center * _frame.Zoom;
            _ground.transform.localScale = new Vector3(_frame.Zoom, _frame.Zoom, 1f);
        }

        private void Rebuild()
        {
            var size = _window.rect.size;
            if (_span > 0f)
            {
                _projection = new MapProjection(size.x / _span);
            }
            else
            {
                _projection = MapProjection.Fit(_scene, size, out _center);
                ApplyFrame();
            }
            _shapes.Build(_scene, _projection, _theme);
            _ground.Show(_shapes);
        }

        private MapMarker At(List<MapMarker> pool, int index, MapMarker prefab)
        {
            if (index == pool.Count)
            {
                pool.Add(Instantiate(prefab, _markerParent));
            }
            var marker = pool[index];
            if (!marker.gameObject.activeSelf)
            {
                marker.gameObject.SetActive(true);
            }
            return marker;
        }

        private static void HideFrom(List<MapMarker> pool, int count)
        {
            for (var i = count; i < pool.Count; i++)
            {
                pool[i].gameObject.SetActive(false);
            }
        }

        private static int CountOpen(IReadOnlyList<MapSolid> doors)
        {
            var count = 0;
            for (var i = 0; i < doors.Count; i++)
            {
                count += doors[i].IsBlocking ? 0 : 1;
            }
            return count;
        }
    }
}

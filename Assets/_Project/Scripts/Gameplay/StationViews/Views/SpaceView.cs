using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>One space of the station: its gray-box, or the prefab that replaces it.</summary>
    public sealed class SpaceView
    {
        // Floors that overlap at a doorway must not share a height. Ground decals lie at 0.01.
        private const float RoomFloorHeight = 0.006f;
        private const float CorridorFloorHeight = 0.003f;

        private readonly StationSpace _space;
        private readonly StationBlocks _blocks;
        private readonly StationViewsSettings _settings;
        private readonly Transform _root;
        private readonly GameObject _prefab;
        private readonly IVisualStateReceiver[] _receivers;
        private readonly List<IShapeDecal> _tapes = new();
        private GameObject _built;
        private bool _isShown;
        private bool _isWorking;

        public SpaceView(StationSpace space, StationBlocks blocks, IVisualFactory factory, StationViewsSettings settings,
            Transform parent)
        {
            _space = space;
            _blocks = blocks;
            _settings = settings;
            _root = new GameObject(space.Id).transform;
            _root.SetParent(parent, false);
            if (space.Plan.Prefab != null)
            {
                _prefab = Object.Instantiate(space.Plan.Prefab, _root);
                _prefab.transform.SetPositionAndRotation(space.Plan.Center.ToWorld(),
                    Quaternion.Euler(0f, -space.Plan.RotationDegrees, 0f));
                _receivers = _prefab.GetComponentsInChildren<IVisualStateReceiver>(true);
            }
            if (IsRoom && space.Id != StationLayoutSettings.Hub)
            {
                foreach (var _ in space.Openings)
                {
                    _tapes.Add(factory.CreateDecal(_root));
                }
            }
        }

        public StationSpace Space => _space;

        public string Id => _space.Id;

        /// <summary>A corridor is always there; rooms and the hub are shown one at a time.</summary>
        public bool IsRoom => _space.Rim != null;

        public void SetVisible(bool isVisible)
        {
            if (_root.gameObject.activeSelf != isVisible)
            {
                _root.gameObject.SetActive(isVisible);
            }
        }

        public void Show(bool isWorking)
        {
            if (_isShown && _isWorking == isWorking)
            {
                return;
            }
            _isShown = true;
            _isWorking = isWorking;
            Rebuild();
        }

        public void AddCasters(PlaceLighting lighting)
        {
            foreach (var item in _space.Furniture)
            {
                if (item.Show != FurnitureShow.WhenBroken && item.IsShown(_isWorking))
                {
                    lighting.AddCaster(item.Caster);
                }
            }
        }

        private void Rebuild()
        {
            ShowTapes();
            if (_prefab != null)
            {
                foreach (var receiver in _receivers)
                {
                    receiver.ShowState(_isWorking ? VisualStates.Repaired : VisualStates.Broken);
                }
                return;
            }
            if (_built != null)
            {
                Object.Destroy(_built);
            }
            _built = new GameObject("Gray-box");
            _built.transform.SetParent(_root, false);
            var parent = _built.transform;
            _blocks.BuildFloor(_space.Outline, IsRoom ? FurnitureKinds.Floor : FurnitureKinds.Corridor,
                IsRoom ? RoomFloorHeight : CorridorFloorHeight, parent);
            _blocks.Build(_space.Walls, FurnitureKinds.Wall, parent);
            foreach (var item in _space.Furniture)
            {
                if (item.IsShown(_isWorking))
                {
                    _blocks.Build(item.Solid, parent);
                }
            }
        }

        private void ShowTapes()
        {
            for (var i = 0; i < _tapes.Count; i++)
            {
                if (_isWorking)
                {
                    _tapes[i].Hide();
                    continue;
                }
                var opening = _space.Openings[i];
                _tapes[i].ShowStrip(opening.From, opening.To, _settings.TapeWidth, _settings.Tape);
            }
        }
    }
}

using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>One space of the station: its gray-box, or the prefab that replaces it, and its broken look.</summary>
    public sealed class SpaceView
    {
        // Floors that overlap at a doorway must not share a height. Ground decals lie at 0.01.
        private const float RoomFloorHeight = 0.006f;
        private const float CorridorFloorHeight = 0.003f;

        private readonly StationSpace _space;
        private readonly bool _isRoom;
        private readonly StationBlocks _blocks;
        private readonly StationViewsSettings _settings;
        private readonly Transform _root;
        private readonly GameObject _prefab;
        private readonly IVisualStateReceiver[] _receivers;
        private readonly IShapeDecal _glow;
        private readonly SparkView _sparks;
        private readonly List<IShapeDecal> _tapes = new();
        private GameObject _built;
        private bool _isShown;
        private bool _isWorking;

        /// <param name="spot">Null for the hub and corridors, which never break.</param>
        public SpaceView(StationSpace space, StationSpot? spot, StationBlocks blocks, IVisualFactory factory,
            StationViewsSettings settings, Transform parent)
        {
            _space = space;
            _isRoom = spot.HasValue || space.Id == StationLayoutSettings.Hub;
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
            if (spot.HasValue)
            {
                _glow = factory.CreateDecal(_root);
                _sparks = new SparkView(factory.CreateDecal(_root), spot.Value.SparkPosition, space.Id, settings);
                foreach (var _ in space.Openings)
                {
                    _tapes.Add(factory.CreateDecal(_root));
                }
            }
        }

        public string Id => _space.Id;

        public void Show(bool isWorking)
        {
            if (_isShown && _isWorking == isWorking)
            {
                return;
            }
            _isShown = true;
            _isWorking = isWorking;
            if (_prefab != null)
            {
                foreach (var receiver in _receivers)
                {
                    receiver.ShowState(isWorking ? VisualStates.Repaired : VisualStates.Broken);
                }
            }
            else
            {
                Rebuild(isWorking);
            }
            ShowLights(isWorking);
        }

        public void Refresh(float time)
        {
            if (!_isWorking)
            {
                _sparks?.Refresh(time);
            }
        }

        private void Rebuild(bool isWorking)
        {
            if (_built != null)
            {
                Object.Destroy(_built);
            }
            _built = new GameObject("Gray-box");
            _built.transform.SetParent(_root, false);
            var light = isWorking ? Color.white : _settings.BrokenLight;
            var parent = _built.transform;
            _blocks.BuildFloor(_space.Outline, _isRoom ? FurnitureKinds.Floor : FurnitureKinds.Corridor,
                _isRoom ? RoomFloorHeight : CorridorFloorHeight, parent, light);
            _blocks.Build(_space.Walls, FurnitureKinds.Wall, parent, light);
            foreach (var item in _space.Furniture)
            {
                if (item.IsShown(isWorking))
                {
                    _blocks.Build(item.Solid, parent, light);
                }
            }
        }

        private void ShowLights(bool isWorking)
        {
            if (_glow == null)
            {
                return;
            }
            if (isWorking)
            {
                var size = _space.Plan.Size;
                _glow.ShowDisc(_space.Plan.Center, Mathf.Min(size.x, size.y) * _settings.LampGlowShare, _settings.LampGlow);
                _sparks.Hide();
            }
            else
            {
                _glow.Hide();
            }
            for (var i = 0; i < _tapes.Count; i++)
            {
                if (isWorking)
                {
                    _tapes[i].Hide();
                }
                else
                {
                    var opening = _space.Openings[i];
                    _tapes[i].ShowStrip(opening.From, opening.To, _settings.TapeWidth, _settings.Tape);
                }
            }
        }
    }
}

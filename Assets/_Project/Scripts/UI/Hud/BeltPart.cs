using System;
using Novent.Core;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Gear;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>The four tool slots; fades while nobody touches it.</summary>
    public sealed class BeltPart : HudPart
    {
        [SerializeField] private BeltSlot[] _slots = Array.Empty<BeltSlot>();
        [SerializeField] private ThemedText _toolName;
        [SerializeField] private CanvasGroup _group;

        private IGear _gear;
        private IEquipment _equipment;
        private Shown<int> _active;
        private float _nameLeft;
        private float _idle;

        protected override void OnBegin()
        {
            _gear = Services.Get<IGear>();
            Services.TryGet(out _equipment);
            _active.Forget();
            for (var i = 0; i < _slots.Length; i++)
            {
                _slots[i].Forget(i);
            }
        }

        public override void Refresh(float deltaTime)
        {
            var belt = _gear.Belt;
            if (belt == null)
            {
                return;
            }
            if (_active.Changes(belt.ActiveIndex))
            {
                _nameLeft = Settings.ToolNameSeconds;
                _idle = 0f;
                _toolName.Set(Text.Name(belt.ActiveToolId));
            }
            for (var i = 0; i < _slots.Length && i < belt.Slots.Count; i++)
            {
                var isActive = i == belt.ActiveIndex;
                _slots[i].Show(belt.Slots[i], isActive, _equipment != null ? _equipment.LevelOf(belt.Slots[i]) : 0);
                _slots[i].ShowUse(isActive ? belt.CooldownRatio : 0f, isActive ? belt.Ammo : -1, belt.AmmoCapacity);
            }
            _idle = belt.IsBeamActive || belt.CooldownRatio > 0f ? 0f : _idle + deltaTime;
            _nameLeft -= deltaTime;
            SetActive(_toolName, _nameLeft > 0f);
            _group.alpha = _idle > Settings.BeltIdleSeconds ? Settings.BeltIdleAlpha : 1f;
        }
    }
}

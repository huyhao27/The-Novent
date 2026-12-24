using Novent.Core;
using Novent.Gameplay.Shared.Creatures;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Scrapmaw's bar: health, and what has to be done to hurt it.</summary>
    public sealed class BossPart : HudPart
    {
        [SerializeField] private RectTransform _root;
        [SerializeField] private ThemedText _name;
        [SerializeField] private ThemedText _hint;
        [SerializeField] private UiGauge _health;

        private ICreatures _creatures;
        private Shown<int> _state;

        protected override void OnBegin()
        {
            _creatures = Services.Get<ICreatures>();
            _state.Forget();
        }

        public override void Refresh(float deltaTime)
        {
            var boss = _creatures.Boss;
            var isShown = boss != null && boss.IsFighting;
            SetActive(_root, isShown);
            if (!isShown)
            {
                return;
            }
            if (_creatures.TryGet(boss.Id, out var body) && body.MaxHp > 0f)
            {
                _health.SetRatio(body.Hp / body.MaxHp);
            }
            var state = boss.IsCoreOpen ? -1 : boss.Phase == 1 ? boss.AnchorsLeft : -2;
            if (_state.Changes(state))
            {
                _name.Set(Text.Name(boss.Id));
                _hint.Set(state switch
                {
                    -1 => Text.Get("ui.hud.boss-open"),
                    -2 => Text.Get("ui.hud.boss-loose"),
                    _ => Text.Get("ui.hud.boss-anchors", state)
                });
            }
        }
    }
}

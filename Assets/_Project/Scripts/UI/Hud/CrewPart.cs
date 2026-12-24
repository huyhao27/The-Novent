using System;
using Novent.Core;
using Novent.Gameplay.Shared.Player;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Oxy of the other players, so the crew knows who has to turn back.</summary>
    public sealed class CrewPart : HudPart
    {
        [SerializeField] private UiGauge[] _mates = Array.Empty<UiGauge>();

        private IFlyers _flyers;
        private Shown<int>[] _percents;

        protected override void OnBegin()
        {
            _flyers = Services.Get<IFlyers>();
            _percents = new Shown<int>[_mates.Length];
        }

        public override void Refresh(float deltaTime)
        {
            var used = 0;
            var all = _flyers.All;
            for (var i = 0; i < all.Count && used < _mates.Length; i++)
            {
                if (all[i] == _flyers.Local)
                {
                    continue;
                }
                var ratio = OxygenReader.RatioOf(all[i]);
                var percent = Mathf.CeilToInt(ratio * 100f);
                _mates[used].SetVisible(true);
                _mates[used].SetRatio(ratio);
                if (_percents[used].Changes(percent))
                {
                    _mates[used].SetText(Text.Get("ui.hud.mate", used + 1, percent));
                }
                used++;
            }
            for (var i = used; i < _mates.Length; i++)
            {
                _mates[i].SetVisible(false);
            }
        }
    }
}

using System;
using Novent.Core;
using Novent.Gameplay.Shared.Expedition;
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
        private IExpedition _expedition;
        private Shown<(int Percent, bool IsSuffocating, bool CanShare)>[] _labels;

        protected override void OnBegin()
        {
            _flyers = Services.Get<IFlyers>();
            _expedition = Services.Get<IExpedition>();
            _labels = new Shown<(int, bool, bool)>[_mates.Length];
        }

        public override void Refresh(float deltaTime)
        {
            var used = 0;
            var all = _flyers.All;
            var local = _flyers.Local;
            var shareTarget = local != null ? _expedition.ShareTarget(local) : null;
            for (var i = 0; i < all.Count && used < _mates.Length; i++)
            {
                var mate = all[i];
                if (mate == local || !_expedition.IsFlying(mate.Owner))
                {
                    continue;
                }
                var ratio = OxygenReader.RatioOf(all[i]);
                var percent = Mathf.CeilToInt(ratio * 100f);
                _mates[used].SetVisible(true);
                _mates[used].SetRatio(ratio);
                var canShare = shareTarget == mate.Owner;
                if (_labels[used].Changes((percent, mate.IsSuffocating, canShare)))
                {
                    var label = mate.IsSuffocating ? Text.Get("ui.hud.mate-suffocating", used + 1)
                        : Text.Get("ui.hud.mate", used + 1, percent);
                    _mates[used].SetText(canShare ? Text.Get("ui.hud.share-oxygen", label, Text.Get("ui.key.Share")) : label);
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

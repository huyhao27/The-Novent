using Novent.Core;
using Novent.Gameplay.Shared.Player;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Dash cooldown; gone while the dash is ready.</summary>
    public sealed class DashPart : HudPart
    {
        [SerializeField] private UiGauge _gauge;

        private IFlyers _flyers;

        protected override void OnBegin()
        {
            _flyers = Services.Get<IFlyers>();
        }

        public override void Refresh(float deltaTime)
        {
            var flyer = _flyers.Local;
            var remaining = flyer != null && flyer.DashCooldown > 0f ? flyer.DashCooldownRemaining / flyer.DashCooldown : 0f;
            _gauge.SetVisible(remaining > 0f);
            if (remaining > 0f)
            {
                _gauge.SetRatio(1f - remaining);
            }
        }
    }
}

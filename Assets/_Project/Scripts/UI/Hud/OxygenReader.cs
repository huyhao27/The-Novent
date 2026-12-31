using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Player;

namespace Novent.UI.Hud
{
    /// <summary>Turns the flyer's tank into what the gauge says.</summary>
    public sealed class OxygenReader
    {
        private readonly HudSettings _settings;
        private float _calmDrain;

        public OxygenReader(HudSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Reset();
        }

        public void Reset()
        {
            _calmDrain = float.PositiveInfinity;
        }

        public OxygenLevel LevelOf(IFlyer flyer)
        {
            var ratio = RatioOf(flyer);
            return ratio <= _settings.OxygenCriticalRatio ? OxygenLevel.Critical
                : ratio <= _settings.OxygenLowRatio ? OxygenLevel.Low
                : ratio <= _settings.OxygenHalfRatio ? OxygenLevel.Half : OxygenLevel.Fine;
        }

        public static float RatioOf(IFlyer flyer)
        {
            return flyer.MaxOxygen > 0f ? flyer.Oxygen / flyer.MaxOxygen : 0f;
        }

        public static TextRef BottleRefill(float oxygenLeft) => oxygenLeft > 0.5f
            ? new TextRef("ui.hud.oxygen-refill", (int)Math.Floor(oxygenLeft))
            : new TextRef("ui.hud.oxygen-refill-max");

        // The base drain depends on suit and scene, so the calmest value seen this trip is the reference.
        public bool IsDrainingFast(IFlyer flyer)
        {
            if (flyer.OxygenDrain > 0f)
            {
                _calmDrain = Math.Min(_calmDrain, flyer.OxygenDrain);
            }
            return flyer.TowedPodId != null || flyer.OxygenDrain > _calmDrain * _settings.FastDrainFactor;
        }
    }
}

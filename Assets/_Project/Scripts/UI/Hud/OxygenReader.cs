using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Turns the local tank and current scene into HUD values.</summary>
    public sealed class OxygenReader
    {
        private const float HalfFlashSeconds = 0.6f;
        private const float RepeatFlashSeconds = 0.33f;

        private readonly HudSettings _settings;

        public OxygenReader(HudSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public OxygenLevel LevelOf(IFlyer flyer)
        {
            // Back in the station or out of the trip: the tank is nobody's worry any more.
            if (!flyer.IsOutside || (flyer.UsesHostOxygen && !flyer.IsSuffocating && flyer.Oxygen <= 0f))
            {
                return OxygenLevel.Fine;
            }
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

        public static int? DistanceToStation(MapScene scene, IFlyer flyer)
        {
            if (scene == null || scene.Id == SceneIds.Cinder)
            {
                return null;
            }
            var metres = Vector2.Distance(flyer.Position, scene.AirlockPoint ?? scene.Spawn);
            return Mathf.FloorToInt(metres + 0.5f);
        }

        public static string DrainMarks(IFlyer flyer)
        {
            return flyer.OxygenDrainMarks >= 2 ? "\u203A\u203A" : flyer.OxygenDrainMarks == 1 ? "\u203A" : "";
        }

        public static string WarningKey(OxygenLevel level)
        {
            return level switch
            {
                OxygenLevel.Low => "ui.hud.oxygen-low",
                OxygenLevel.Critical => "ui.hud.oxygen-critical",
                _ => null
            };
        }

        public static float Flash(OxygenLevel level, float secondsSinceCrossing, bool isReduced)
        {
            if (level == OxygenLevel.Fine || secondsSinceCrossing < 0f || float.IsInfinity(secondsSinceCrossing) || isReduced)
            {
                return 0f;
            }
            if (level == OxygenLevel.Half)
            {
                return Mathf.Clamp01(1f - secondsSinceCrossing / HalfFlashSeconds);
            }
            var interval = level == OxygenLevel.Low ? 1.5f : 0.7f;
            return Mathf.Clamp01(1f - (secondsSinceCrossing % interval) / RepeatFlashSeconds);
        }
    }
}

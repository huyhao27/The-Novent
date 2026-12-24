using UnityEngine;

namespace Novent.UI.Hud
{
    [CreateAssetMenu(menuName = "Novent/UI/HUD Config", fileName = "HudConfig")]
    public sealed class HudConfig : ScriptableObject
    {
        [SerializeField] private HudSettings _settings = new();

        public HudSettings Settings => _settings;

        /// <summary>The asset's values, or the defaults when no asset is assigned.</summary>
        public static HudSettings Of(HudConfig config)
        {
            return config != null ? config.Settings : new HudSettings();
        }
    }
}

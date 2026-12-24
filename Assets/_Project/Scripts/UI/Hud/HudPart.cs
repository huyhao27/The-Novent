using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.UI.Screens;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>One independent block of a HUD panel. Runs only while the panel is open.</summary>
    public abstract class HudPart : MonoBehaviour
    {
        [Tooltip("Empty = default values.")]
        [SerializeField] private HudConfig _config;

        protected HudSettings Settings { get; private set; }

        protected UiText Text { get; private set; }

        /// <summary>The panel opened: take services and forget what was shown.</summary>
        public void Begin()
        {
            Settings ??= HudConfig.Of(_config);
            Text ??= new UiText(Services.Get<IGameText>());
            OnBegin();
        }

        public void End()
        {
            OnEnd();
        }

        /// <summary>Called every frame while the panel is open.</summary>
        public abstract void Refresh(float deltaTime);

        protected virtual void OnBegin()
        {
        }

        protected virtual void OnEnd()
        {
        }

        protected static void SetActive(Component target, bool isActive)
        {
            if (target != null && target.gameObject.activeSelf != isActive)
            {
                target.gameObject.SetActive(isActive);
            }
        }
    }
}

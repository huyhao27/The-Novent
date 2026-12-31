using System;
using Novent.Core;
using Novent.UI.Menu;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>A HUD is a set of parts; which ones is decided in the prefab.</summary>
    public abstract class HudPanel : Panel
    {
        [SerializeField] private HudPart[] _parts = Array.Empty<HudPart>();

        private UiSettings _settings;
        private float _scale;

        internal T Part<T>() where T : HudPart
        {
            foreach (var part in _parts)
            {
                if (part is T match)
                {
                    return match;
                }
            }
            return null;
        }

        protected override void OnOpened()
        {
            Services.TryGet(out _settings);
            foreach (var part in _parts)
            {
                part.Begin();
            }
        }

        protected override void OnClosed()
        {
            foreach (var part in _parts)
            {
                part.End();
            }
        }

        // Scaled around its centre and stretched back by the same amount, so corners stay in their corners.
        private void ApplyScale()
        {
            var scale = _settings != null ? _settings.Scale : 1f;
            if (Mathf.Approximately(scale, _scale))
            {
                return;
            }
            _scale = scale;
            var half = 0.5f / scale;
            var rect = (RectTransform)transform;
            rect.localScale = new Vector3(scale, scale, 1f);
            rect.anchorMin = new Vector2(0.5f - half, 0.5f - half);
            rect.anchorMax = new Vector2(0.5f + half, 0.5f + half);
        }

        // Parts follow the camera, which moves in LateUpdate; the canvas is drawn after both.
        private void LateUpdate()
        {
            if (!IsOpen)
            {
                return;
            }
            ApplyScale();
            for (var i = 0; i < _parts.Length; i++)
            {
                _parts[i].Refresh(Time.unscaledDeltaTime);
            }
        }

        private void OnDestroy()
        {
            if (!IsOpen)
            {
                return;
            }
            // Destroyed with its scene while open: parts still hold event subscriptions.
            foreach (var part in _parts)
            {
                if (part != null)
                {
                    part.End();
                }
            }
        }
    }
}

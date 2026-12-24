using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Widgets
{
    /// <summary>A bar, column or ring filled from 0 to 1. The fill direction is set on its Image.</summary>
    public sealed class UiGauge : MonoBehaviour
    {
        [SerializeField] private Image _fill;
        [SerializeField] private ThemedImage _fillSkin;
        [SerializeField] private ThemedText _value;

        [Tooltip("Steps the fill snaps to; 0 = smooth.")]
        [SerializeField, Min(0)] private int _steps;

        public void SetVisible(bool isVisible)
        {
            if (gameObject.activeSelf != isVisible)
            {
                gameObject.SetActive(isVisible);
            }
        }

        public void SetRatio(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            _fill.fillAmount = _steps > 0 ? Mathf.Ceil(ratio * _steps) / _steps : ratio;
        }

        public void SetSkin(string spriteName, ColorRole color)
        {
            if (_fillSkin != null)
            {
                _fillSkin.SetSprite(spriteName);
                _fillSkin.SetColor(color);
            }
        }

        public void SetText(string text)
        {
            if (_value != null)
            {
                _value.SetOrHide(text);
            }
        }

        public void SetTextColor(ColorRole color)
        {
            if (_value != null)
            {
                _value.SetColor(color);
            }
        }
    }
}

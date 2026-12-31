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
        [SerializeField] private RectTransform _threshold;

        [Tooltip("Steps the fill snaps to; 0 = smooth.")]
        [SerializeField, Min(0)] private int _steps;

        private Image[] _tiles;
        private ThemedImage[] _tileSkins;

        public void RepeatFill(int count)
        {
            if (_tiles != null)
            {
                return;
            }
            _tiles = new Image[count];
            _tileSkins = new ThemedImage[count];
            var original = _fill.rectTransform;
            var strip = new GameObject("Fill Strip", typeof(RectTransform)).GetComponent<RectTransform>();
            strip.SetParent(original.parent, false);
            strip.SetSiblingIndex(original.GetSiblingIndex());
            strip.anchorMin = original.anchorMin;
            strip.anchorMax = original.anchorMax;
            strip.offsetMin = original.offsetMin;
            strip.offsetMax = original.offsetMax;
            original.SetParent(strip, false);
            for (var i = 0; i < count; i++)
            {
                var tile = i == 0 ? _fill : Instantiate(_fill, strip, false);
                _tiles[i] = tile;
                _tileSkins[i] = tile.GetComponent<ThemedImage>();
                tile.rectTransform.anchorMin = new Vector2(i / (float)count, 0f);
                tile.rectTransform.anchorMax = new Vector2((i + 1f) / count, 1f);
                tile.rectTransform.offsetMin = tile.rectTransform.offsetMax = Vector2.zero;
            }
        }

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
            ratio = _steps > 0 ? Mathf.Ceil(ratio * _steps) / _steps : ratio;
            if (_tiles == null)
            {
                _fill.fillAmount = ratio;
                return;
            }
            for (var i = 0; i < _tiles.Length; i++)
            {
                _tiles[i].fillAmount = Mathf.Clamp01(ratio * _tiles.Length - i);
            }
        }

        public void SetSkin(string spriteName, ColorRole color)
        {
            if (_tileSkins == null)
            {
                SetSkin(_fillSkin, spriteName, color);
                return;
            }
            foreach (var skin in _tileSkins)
            {
                SetSkin(skin, spriteName, color);
            }
        }

        private static void SetSkin(ThemedImage skin, string spriteName, ColorRole color)
        {
            if (skin != null)
            {
                skin.SetSprite(spriteName);
                skin.SetColor(color);
            }
        }

        public void SetThreshold(float ratio)
        {
            if (_threshold != null)
            {
                ratio = Mathf.Clamp01(ratio);
                _threshold.anchorMin = new Vector2(ratio, _threshold.anchorMin.y);
                _threshold.anchorMax = new Vector2(ratio, _threshold.anchorMax.y);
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

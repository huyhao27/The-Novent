using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Widgets
{
    /// <summary>A short text above the control it explains, kept inside its parent.</summary>
    public sealed class UiTooltip : MonoBehaviour
    {
        [SerializeField] private ThemedText _text;

        [Tooltip("Pixels between the control and the tooltip.")]
        [SerializeField] private float _gap = 12f;

        private readonly Vector3[] _corners = new Vector3[4];

        public void Show(string text, RectTransform target)
        {
            var hasText = !string.IsNullOrEmpty(text);
            gameObject.SetActive(hasText);
            if (!hasText)
            {
                return;
            }
            _text.Set(text);
            var self = (RectTransform)transform;
            var parent = (RectTransform)self.parent;
            target.GetWorldCorners(_corners);
            var top = parent.InverseTransformPoint((_corners[1] + _corners[2]) * 0.5f);
            var half = self.rect.width * 0.5f;
            var area = parent.rect;
            var x = Mathf.Clamp(top.x, area.xMin + half, area.xMax - half);
            var y = Mathf.Min(top.y + _gap + self.rect.height * self.pivot.y, area.yMax - self.rect.height * (1f - self.pivot.y));
            self.localPosition = new Vector3(x, y, 0f);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}

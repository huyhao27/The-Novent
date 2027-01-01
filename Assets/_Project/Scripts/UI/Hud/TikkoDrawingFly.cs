using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Hud
{
    /// <summary>
    /// Tikko's drawing flies once to the notebook button, where it is filed (web 164, GD-189), and removes
    /// itself.
    /// </summary>
    public sealed class TikkoDrawingFly : MonoBehaviour
    {
        private const string SeenKey = "tut.t65";
        private const float Seconds = 1.2f;
        private const float Size = 72f;

        private RectTransform _rect;
        private Image _image;
        private Vector2 _from;
        private Vector2 _to;
        private float _time;

        /// <summary>Only the first time on this machine; with reduced motion it is filed without a flight.</summary>
        public static void PlayOnce(RectTransform button, bool isCalm)
        {
            // shortcut: kept per machine, not per world, like the practice buoy.
            if (button == null || PlayerPrefs.GetInt(SeenKey, 0) == 1)
            {
                return;
            }
            PlayerPrefs.SetInt(SeenKey, 1);
            var sprite = UiIcons.Find(null, "ILL_TikkoNote/default");
            if (isCalm || sprite == null)
            {
                return;
            }
            var image = new GameObject("TikkoDrawing", typeof(RectTransform)).AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var fly = image.gameObject.AddComponent<TikkoDrawingFly>();
            fly._image = image;
            fly._rect = image.rectTransform;
            fly._rect.SetParent(button, false);
            fly._rect.sizeDelta = new Vector2(Size, Size);
            // Under the button, coming from the lower left of the screen.
            fly._to = new Vector2(0f, -(button.rect.height + Size) / 2f - 8f);
            var screen = button.GetComponentInParent<Canvas>().rootCanvas.GetComponent<RectTransform>().rect.size;
            fly._from = fly._to + new Vector2(-0.4f * screen.x, -0.4f * screen.y);
            fly.Apply();
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            if (_time >= Seconds)
            {
                Destroy(gameObject);
                return;
            }
            Apply();
        }

        // Fades in, arrives at 80 %, then shrinks into the button.
        private void Apply()
        {
            var t = _time / Seconds;
            var travel = Mathf.Clamp01(t / 0.8f);
            var ease = 1f - (1f - travel) * (1f - travel);
            var leave = Mathf.Clamp01((t - 0.8f) / 0.2f);
            _rect.anchoredPosition = Vector2.Lerp(_from, _to, ease);
            _rect.localScale = Vector3.one * (leave > 0f ? 1f - 0.5f * leave : 2f - ease);
            _image.color = new Color(1f, 1f, 1f, Mathf.Min(1f, t / 0.1f) * (1f - leave));
        }
    }
}

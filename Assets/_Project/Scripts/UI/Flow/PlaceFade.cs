using Novent.Gameplay.Shared.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Flow
{
    /// <summary>
    /// The port appears out of the dark, and so does the place after it: their pictures have nothing in
    /// common. Lies over the world and under the HUD, and removes itself.
    /// </summary>
    public sealed class PlaceFade : MonoBehaviour
    {
        private const float Seconds = 0.4f;
        private const int UnderTheHud = -1;

        // The first frame of a scene is long and would swallow the fade.
        private const float LongestFrame = 0.05f;

        private static readonly Color s_dark = new Color32(0x05, 0x06, 0x0F, 0xFF);

        private Image _cover;
        private float _left = Seconds;

        /// <param name="from">Null when a world has just been opened.</param>
        public static bool IsNeeded(GameScene? from, GameScene? to)
        {
            return from.HasValue && from != to && (from == GameScene.Port || to == GameScene.Port);
        }

        public static void Play()
        {
            var canvas = new GameObject("PlaceFade").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = UnderTheHud;
            var cover = new GameObject("Cover").AddComponent<Image>();
            cover.transform.SetParent(canvas.transform, false);
            cover.rectTransform.anchorMin = Vector2.zero;
            cover.rectTransform.anchorMax = Vector2.one;
            cover.rectTransform.sizeDelta = Vector2.zero;
            cover.raycastTarget = false;
            cover.color = s_dark;
            canvas.gameObject.AddComponent<PlaceFade>()._cover = cover;
        }

        private void Update()
        {
            _left -= Mathf.Min(Time.unscaledDeltaTime, LongestFrame);
            var color = s_dark;
            color.a = Mathf.Clamp01(_left / Seconds);
            _cover.color = color;
            if (_left <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}

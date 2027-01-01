using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Story
{
    /// <summary>
    /// The empty port behind a talk with Elonko or Trumbo, his ship beside it (web 164): the painting of the
    /// trading hour laid out on a canvas under the HUD, so the station stays loaded.
    /// </summary>
    public sealed class VipPortBackdrop : MonoBehaviour
    {
        private const string PaintingId = "KH07-giao-thuong";
        private const int UnderTheHud = -1;
        // The port camera (PortViewsSettings): half the view height and the screen point it looks at, u.
        private const float CameraSize = 7.6f;
        private const float ReferenceHeight = 1080f;
        private const float PerUnit = ReferenceHeight / (2f * CameraSize);
        private static readonly Vector2 s_focus = IsoView.ToScreen(new Vector2(-0.85f, -0.85f));
        private static readonly Color s_sky = new Color32(0x05, 0x06, 0x0F, 0xFF);

        private UiTheme _theme;
        private Image _ship;
        private string _shipId;
        private int _laps;
        private float _time;
        private bool _isCalm;

        public bool IsFlying => _laps > 0 && _time < VipFlight.LapSeconds * _laps;

        /// <summary>The talks that take place at the port; the ones over the speaker do not.</summary>
        public static bool IsNeeded(string sceneId)
        {
            return sceneId != null && (sceneId.StartsWith("fizzo-") || sceneId.StartsWith("dobu-"))
                && !sceneId.EndsWith("-loa");
        }

        public static VipPortBackdrop Open(string sceneId, UiTheme theme, bool isCalm)
        {
            var root = new GameObject("VipPortBackdrop");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = UnderTheHud;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, ReferenceHeight);
            // Covers any screen: a wider one cuts the top and bottom of the painting, never leaves its sides bare.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;
            var backdrop = root.AddComponent<VipPortBackdrop>();
            backdrop._theme = theme;
            backdrop._isCalm = isCalm;
            backdrop.Build(sceneId.StartsWith("fizzo-") ? "PORT_Ship_Elonko" : "PORT_Ship_Trumbo");
            return backdrop;
        }

        public void Fly(int laps)
        {
            _laps = laps;
            _time = 0f;
        }

        public void SkipFlight()
        {
            _time = VipFlight.LapSeconds * _laps;
            PlaceShip();
        }

        private void Update()
        {
            if (!IsFlying)
            {
                return;
            }
            _time += Time.unscaledDeltaTime;
            PlaceShip();
        }

        private void Build(string shipId)
        {
            var sky = Add<Image>("Sky");
            sky.color = s_sky;
            sky.rectTransform.anchorMin = Vector2.zero;
            sky.rectTransform.anchorMax = Vector2.one;
            sky.rectTransform.sizeDelta = Vector2.zero;

            var place = new PaintedLibrary().Load(PaintingId);
            if (place != null)
            {
                foreach (var piece in InDrawOrder(place.Pieces))
                {
                    var image = Add<RawImage>(piece.Key);
                    image.texture = piece.Texture;
                    image.rectTransform.sizeDelta = piece.Size * PerUnit;
                    image.rectTransform.anchoredPosition = (piece.Middle - s_focus) * PerUnit;
                }
            }

            _shipId = shipId;
            _ship = Add<Image>("Ship");
            PlaceShip();
        }

        // Ground first, then what stands on it from far to near. Lamps that glow belong to docked ships.
        private static List<PaintedPiece> InDrawOrder(PaintedPiece[] pieces)
        {
            var shown = new List<PaintedPiece>();
            foreach (var piece in pieces)
            {
                if (piece.Layer <= PaintedLayer.Standing && piece.Frame == 0)
                {
                    shown.Add(piece);
                }
            }
            shown.Sort((a, b) => a.Layer != b.Layer ? a.Layer.CompareTo(b.Layer) : Near(b).CompareTo(Near(a)));
            return shown;
        }

        // Screen height of the nearest corner of its foot.
        private static float Near(PaintedPiece piece)
        {
            var lowest = float.PositiveInfinity;
            if (piece.Foot != null)
            {
                foreach (var corner in piece.Foot)
                {
                    lowest = Mathf.Min(lowest, IsoView.ToScreen(corner).y);
                }
            }
            return float.IsPositiveInfinity(lowest) ? piece.Corner.y - piece.Size.y : lowest;
        }

        private T Add<T>(string label) where T : Graphic
        {
            var graphic = new GameObject(label, typeof(RectTransform)).AddComponent<T>();
            graphic.transform.SetParent(transform, false);
            graphic.raycastTarget = false;
            return graphic;
        }

        private void PlaceShip()
        {
            var p = _laps > 0 ? _time / (VipFlight.LapSeconds * _laps) : 0f;
            var place = VipFlight.At(p, _laps);
            // The picture follows the way it flies: along z it is the narrow one, going away it shows its tail.
            var way = p > 0f && p < 1f ? VipFlight.At(p + 0.01f, _laps) - place : Vector2.zero;
            var isAlong = Mathf.Abs(way.y) > Mathf.Abs(way.x);
            var isAway = (isAlong ? way.y : way.x) > 0f;
            var sprite = UiIcons.Find(_theme, _shipId + (isAway ? "_Behind" : "") + (isAlong ? "_Vertical" : "") + "/default");
            _ship.enabled = sprite != null;
            if (sprite == null)
            {
                return;
            }
            var shake = _laps > 0 && !_isCalm && _time < 0.8f ? Mathf.Sin(_time * 60f) * 0.06f * (1f - _time / 0.8f) : 0f;
            var rect = _ship.rectTransform;
            _ship.sprite = sprite;
            rect.pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            rect.sizeDelta = sprite.rect.size / sprite.pixelsPerUnit * PerUnit;
            rect.anchoredPosition = (IsoView.ToScreen(place) + new Vector2(shake, 0f) - s_focus) * PerUnit;
        }
    }
}

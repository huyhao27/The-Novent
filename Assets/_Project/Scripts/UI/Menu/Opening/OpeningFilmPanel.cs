using Novent.Core;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu.Opening
{
    internal sealed class OpeningFilmPanel : Panel
    {
        private readonly OpeningFilmClock _clock = new();
        private UiSettings _settings;
        private IGameText _text;
        private IOpeningFilmAudio _audio;
        private IGameInput _input;
        private OpeningFilmPicture _picture;
        private Canvas _canvas;
        private TextMeshProUGUI _subtitle;
        private RectTransform _skip;
        private TextMeshProUGUI _skipText;
        private Vector2 _viewport;
        private string _line;
        private int _scene;
        private int _startFrame;
        private bool _hasShownLine;
        private bool _isPlaying;

        public override bool IsFullScreen => true;

        protected override void OnOpened()
        {
            // A cached panel can be replayed with the local preferences and audio service of this scene.
            _clock.Reset();
            _viewport = Vector2.zero;
            _scene = 0;
            _startFrame = Time.frameCount;
            _settings = Services.Get<UiSettings>();
            _text = Services.Get<IGameText>();
            Services.TryGet(out _audio);
            Services.TryGet(out _input);
            if (_picture == null)
            {
                Build();
            }
            _isPlaying = true;
            _audio?.Begin();
            EnterScene();
            Draw();
        }

        protected override bool OnBack()
        {
            Finish();
            return true;
        }

        protected override void OnClosed()
        {
            StopAudio();
        }

        private void OnDestroy()
        {
            StopAudio();
            _picture?.Dispose();
        }

        private void Update()
        {
            if (!IsOpen || Time.frameCount == _startFrame || Panels.Top != this)
            {
                return;
            }
            if (_input != null && _input.WasPressed(InputCommand.Cancel))
            {
                // UiFlow handles Back. Keep this frame from advancing or finishing twice.
                return;
            }
            if (_input != null && _input.WasPressed(InputCommand.FilmAdvance))
            {
                Advance();
            }
            _clock.Step(Time.unscaledDeltaTime, _line.Length, _audio?.IsSpeaking == true);
            if (_clock.IsDone)
            {
                Finish();
                return;
            }
            if (_scene != _clock.Scene)
            {
                EnterScene();
            }
            if (!_hasShownLine && _clock.Age >= _clock.LineDelay)
            {
                _hasShownLine = true;
                _subtitle.text = _line;
                if (_clock.Line != null)
                {
                    _audio?.Speak(_clock.Line);
                }
            }
            _audio?.Follow(_scene, _clock.Age);
            Draw();
        }

        private void Build()
        {
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
            var font = Panels.FilmFont;
            var surface = Stretch(transform, "Opening film picture").gameObject.AddComponent<RawImage>();
            surface.color = Color.white;
            var hit = surface.gameObject.AddComponent<Button>();
            hit.navigation = new Navigation { mode = Navigation.Mode.None };
            hit.transition = Selectable.Transition.None;
            hit.onClick.AddListener(Advance);
            Services.TryGet<IVisualCatalog>(out var catalog);
            _picture = new OpeningFilmPicture(surface, catalog);
            _subtitle = Label(transform, "Opening subtitle", font);
            _subtitle.alignment = TextAlignmentOptions.Bottom;
            _subtitle.outlineColor = new Color32(12, 8, 25, 255);
            _subtitle.outlineWidth = 0.22f;
            _subtitle.enableAutoSizing = true;
            _subtitle.fontSizeMin = 8;
            _subtitle.overflowMode = TextOverflowModes.Ellipsis;

            _skip = Stretch(transform, "Skip opening film");
            _skip.anchorMin = _skip.anchorMax = _skip.pivot = Vector2.one;
            var fill = _skip.gameObject.AddComponent<Image>();
            fill.color = new Color32(43, 49, 97, 255);
            var button = _skip.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(Finish);
            _skipText = Label(_skip, "Skip label", font);
            _skipText.text = _text.Get("ui.intro.skip");
        }

        internal static TextMeshProUGUI Label(Transform parent, string name, TMP_FontAsset font)
        {
            var label = Stretch(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                label.font = font;
            }
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            label.richText = false;
            return label;
        }

        internal static RectTransform Stretch(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private void EnterScene()
        {
            _scene = _clock.Scene;
            _line = _text.Get(_clock.Line);
            _hasShownLine = false;
            _subtitle.text = string.Empty;
            _audio?.EnterScene(_scene);
        }

        private void Draw()
        {
            var scale = Mathf.Max(0.001f, _canvas.scaleFactor);
            var size = ((RectTransform)transform).rect.size;
            var pixels = size * scale;
            if (_viewport != pixels)
            {
                _viewport = pixels;
                var font = Mathf.Max(11, 0.022f * pixels.y) * _settings.Scale / scale;
                var width = Mathf.Max(1, Mathf.Min(40 * font, size.x - 2 * font));
                var subtitle = _subtitle.rectTransform;
                subtitle.anchorMin = subtitle.anchorMax = new Vector2(0.5f, 0);
                subtitle.pivot = new Vector2(0.5f, 0);
                subtitle.anchoredPosition = new Vector2(0, font * 0.55f);
                subtitle.sizeDelta = new Vector2(width, Mathf.Min(size.y * 0.35f, font * 5.2f));
                _subtitle.fontSizeMin = Mathf.Min(font, 8 / scale);
                _subtitle.fontSizeMax = _subtitle.fontSize = font;

                _skip.anchoredPosition = new Vector2(-16, -8) / scale;
                _skip.sizeDelta = new Vector2(118 * _settings.Scale, 48) / scale;
                _skipText.fontSize = 16 * _settings.Scale / scale;
            }
            _picture.Draw(_scene, _clock.Time, _settings.IsMotionReduced, pixels);
        }

        private void Advance()
        {
            if (IsOpen && _clock.SkipScene())
            {
                _audio?.SkipScene();
            }
        }

        private void Finish()
        {
            if (IsOpen)
            {
                _clock.SkipFilm();
                Panels.Close(this);
            }
        }

        private void StopAudio()
        {
            if (_isPlaying)
            {
                _isPlaying = false;
                _audio?.End();
            }
        }
    }
}

using Novent.Core;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Visuals;
using Novent.UI.Hud;
using Novent.UI.Menu;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Hints
{
    /// <summary>One line telling a new player what to do now, and a ring around where to do it.</summary>
    public sealed class HintPart : HudPart
    {
        [SerializeField] private RectTransform _area;
        [SerializeField] private RectTransform _card;
        [SerializeField] private ThemedText _text;

        [Tooltip("Ring over the place meant; blinks when nobody goes there.")]
        [SerializeField] private CanvasGroup _ring;

        [Tooltip("Target arrow pointing right in its rest pose.")]
        [SerializeField] private RectTransform _targetArrow;
        [SerializeField] private RectTransform[] _obstacles;

        [Tooltip("Blinks per second.")]
        [SerializeField] private float _blinkRate = 1.5f;

        [Tooltip("Height of the line above the lower edge while a screen is open; it would lie on the screen's content otherwise.")]
        [SerializeField] private float _heightUnderScreen = 12f;

        private readonly HintFacts _facts = new();
        private HintDirector _director;
        private HintReader _reader;
        private PanelService _panels;
        private IInteractions _interactions;
        private float _hiddenAt = float.NegativeInfinity;
        private UiSettings _settings;
        private Shown<(string Id, int Slot)> _shownText;
        private Shown<bool> _isUrgent;
        private Shown<string> _heardStep;
        private float _height;
        private IVisualCatalog _catalog;
        private Image _mark;

        protected override void OnBegin()
        {
            _panels = Services.Get<PanelService>();
            _settings = Services.Get<UiSettings>();
            _interactions = Services.Get<IInteractions>();
            Services.TryGet(out _catalog);
            ClearTarget();
            _height = _card.anchoredPosition.y;
            _director ??= new HintDirector(Services.Get<HintMemory>(), HintSteps.All);
            _reader = new HintReader(_facts);
            _reader.TripStarted += _director.StartTrip;
            _shownText.Forget();
            _isUrgent.Forget();
            _heardStep.Forget();
        }

        protected override void OnEnd()
        {
            _reader?.Dispose();
            _reader = null;
        }

        public override void Refresh(float deltaTime)
        {
            _reader.Read(_panels.Top);
            _director.Tick(_facts, deltaTime);
            var step = _settings.ShowsHints ? _director.Current : null;
            SetActive(_card, step != null && !step.IsSilent);
            if (step == null)
            {
                ClearTarget();
                return;
            }
            if (step.IsSilent)
            {
                ShowTarget(_panels.Top == null ? step.Target?.Invoke(_facts) : null, step.IsSmallTarget);
                return;
            }
            if (_heardStep.Changes(step.Id))
            {
                UiSounds.Cue(UiCue.HintShown);
            }
            _card.anchoredPosition = new Vector2(0f, _panels.Top != null && _panels.Top.TakesInput ? _heightUnderScreen : _height);
            if (_isUrgent.Changes(step.IsUrgent))
            {
                _text.SetColor(step.IsUrgent ? ColorRole.Warning : ColorRole.Text);
            }
            var textId = step.TextId != null ? step.TextId(_facts) : step.Id;
            var slot = textId == "drill-slot" ? _facts.DrillSlot : 0;
            if (_shownText.Changes((textId, slot)))
            {
                _text.Set(Text.Get(HintSteps.Line(textId, slot)));
            }
            ShowTarget(_panels.Top == null ? step.Target?.Invoke(_facts) : null, step.IsSmallTarget);
        }

        private void ClearTarget()
        {
            SetActive(_ring, false);
            SetActive(_targetArrow, false);
            _hiddenAt = float.NegativeInfinity;
        }

        private void ShowTarget(Vector2? target, bool isSmall)
        {
            if (!target.HasValue || !ScreenAnchor.TryProject(_area, target.Value, 0f, out var point))
            {
                ClearTarget();
                return;
            }

            var tripHud = _panels.OpenPanel<TripHudPanel>();
            var compass = tripHud == null ? null : tripHud.Part<CompassPart>();
            var obstacles = compass == null ? _obstacles : compass.Obstacles ?? _obstacles;
            var isOnScreen = GuidancePlacement.IsVisible(_area.rect, point)
                && !GuidancePlacement.IsCovered(_area, obstacles, point);
            SetActive(_ring, isOnScreen);
            if (_ring != null && isOnScreen)
            {
                _ring.transform.localPosition = point;
                var isSteady = _settings.IsFlickerReduced || _settings.IsMotionReduced;
                var isDim = _director.IsBlinking && !isSteady && Mathf.Repeat(Time.unscaledTime * _blinkRate, 1f) > 0.5f;
                _ring.alpha = isDim ? 0.25f : 1f;
                ShowMark(target.Value, point, isSmall, isSteady);
            }
            if (!isOnScreen)
            {
                _hiddenAt = Time.unscaledTime;
            }

            var actor = _interactions.Actor;
            if (_targetArrow == null || actor == null || !GuidancePlacement.ShowTargetArrow(Time.unscaledTime - _hiddenAt)
                || !ScreenAnchor.TryProject(_area, actor.Position, 0.3f, out var from)
                || !ScreenAnchor.TryProject(_area, actor.Position, 0.6f, out var origin)
                || point == from)
            {
                SetActive(_targetArrow, false);
                return;
            }

            var direction = (point - from).normalized;
            var returnMarker = compass == null ? null : compass.VisibleMarker;
            var promptPart = tripHud == null ? null : tripHud.Part<PromptPart>();
            var prompt = promptPart == null ? null : promptPart.VisiblePrompt;
            _targetArrow.localPosition = GuidancePlacement.Place(_area, origin, direction, 42f, 32f, obstacles, returnMarker, prompt);
            _targetArrow.localRotation = GuidancePlacement.Rotation(direction);
            SetActive(_targetArrow, true);
        }

        // The four corners of web 164 lie on the floor: the picture turned 45 degrees, then pressed flat.
        private void ShowMark(Vector2 target, Vector2 point, bool isSmall, bool isSteady)
        {
            var id = isSmall ? "MARK_Target_Small_Orange" : "MARK_Target_Orange";
            if (_catalog == null || !_catalog.TryGet(id, VisualStates.Default, out var entry) || entry.Sprite == null
                || !ScreenAnchor.TryProject(_area, target + IsoView.PlaneRight, 0f, out var aside))
            {
                return;
            }

            if (_mark == null)
            {
                var item = new GameObject("Mark", typeof(RectTransform), typeof(Image));
                item.transform.SetParent(_ring.transform, false);
                item.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                _mark = item.GetComponent<Image>();
                _mark.raycastTarget = false;
                _ring.transform.localScale = new Vector3(1f, IsoView.Squash, 1f);
                if (_ring.TryGetComponent<Graphic>(out var drawn))
                {
                    drawn.enabled = false;
                }
            }

            var beat = isSteady ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
            _mark.sprite = entry.Sprite;
            _mark.color = new Color(1f, 1f, 1f, 0.7f + 0.3f * beat);
            // 216 px of the picture are 1 u.
            _mark.rectTransform.sizeDelta = entry.Sprite.rect.size * ((aside - point).magnitude * (1f + 0.04f * beat) / 216f);
        }
    }
}

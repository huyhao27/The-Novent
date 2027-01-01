using Novent.Core;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Interaction;
using Novent.UI.Hud;
using Novent.UI.Menu;
using Novent.UI.Theme;
using UnityEngine;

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

        protected override void OnBegin()
        {
            _panels = Services.Get<PanelService>();
            _settings = Services.Get<UiSettings>();
            _interactions = Services.Get<IInteractions>();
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
                ShowTarget(_panels.Top == null ? step.Target?.Invoke(_facts) : null);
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
            ShowTarget(_panels.Top == null ? step.Target?.Invoke(_facts) : null);
        }

        private void ClearTarget()
        {
            SetActive(_ring, false);
            SetActive(_targetArrow, false);
            _hiddenAt = float.NegativeInfinity;
        }

        private void ShowTarget(Vector2? target)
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
    }
}

using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Flow;
using Novent.UI.Menu;
using Novent.UI.Screens;
using Novent.UI.Theme;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Story
{
    /// <summary>Plays one dialogue scene. Click, Submit or the button goes on; Back skips the rest.</summary>
    public sealed class DialoguePanel : Panel
    {
        [SerializeField] private UiTheme _theme;

        [Tooltip("Full-screen picture for scenes that have one, e.g. the wake-up scene.")]
        [SerializeField] private Image _picture;

        [SerializeField] private Image _portrait;
        [SerializeField] private ThemedText _speaker;
        [SerializeField] private ThemedText _line;
        [SerializeField] private Button _next;
        [SerializeField] private ThemedText _nextText;
        [SerializeField] private Button _skip;

        [Tooltip("Covers the screen behind the box, so a click anywhere goes on.")]
        [SerializeField] private Button _anywhere;

        private UiText _text;
        private DialogueScript _script;
        private float _timeLeft;
        private bool _isWaitingForLine;
        private VipPortBackdrop _backdrop;
        private BrakeScenePicture _brake;
        private RawImage _brakeSurface;
        private float _brakeSecond;

        // Elonko's rocket works: before he says so it flies round the port.
        private const string FlightLine = "VO_FIZ_09";

        private void Awake()
        {
            _next.onClick.AddListener(Advance);
            _anywhere.onClick.AddListener(Advance);
            _skip.onClick.AddListener(Finish);
            UiSounds.MarkBack(_skip);
        }

        /// <summary>Call before the panel opens.</summary>
        public void Play(string sceneId)
        {
            Play(new DialogueScript(Services.Get<IContentDatabase>(), sceneId));
        }

        internal void Play(DialogueScript script) => _script = script;

        /// <summary>Call before the panel opens: one line of small talk.</summary>
        public void Say(string speakerId, string lineId)
        {
            _script = new DialogueScript(speakerId, lineId);
        }

        protected override void OnOpened()
        {
            _text ??= new UiText(Services.Get<IGameText>());
            _timeLeft = 0f;
            _isWaitingForLine = false;
            CloseBackdrop();
            if (_script != null && VipPortBackdrop.IsNeeded(_script.SceneId))
            {
                var isCalm = Services.TryGet<UiSettings>(out var settings) && settings.IsMotionReduced;
                _backdrop = VipPortBackdrop.Open(_script.SceneId, _theme, isCalm);
            }
            if (_script != null && _script.SceneId == StoryScenes.BrakeStop)
            {
                OpenBrake();
                return;
            }
            Show();
        }

        protected override void OnClosed()
        {
            CloseBackdrop();
            Tell(null, null, null);
        }

        private void CloseBackdrop()
        {
            if (_backdrop != null)
            {
                Destroy(_backdrop.gameObject);
                _backdrop = null;
            }
            SetHidden(false);
            CloseBrake();
        }

        // No words and no voice: only the picture and the button, which waits for the station to stand still.
        private void OpenBrake()
        {
            var isCalm = Services.TryGet<UiSettings>(out var settings) && settings.IsMotionReduced;
            var surface = new GameObject("BrakeScene", typeof(RectTransform), typeof(RawImage));
            var area = (RectTransform)surface.transform;
            area.SetParent(_picture.transform.parent, false);
            area.SetSiblingIndex(_picture.transform.GetSiblingIndex() + 1);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
            _brakeSurface = surface.GetComponent<RawImage>();
            _brakeSurface.raycastTarget = false;
            Services.TryGet<IVisualCatalog>(out var catalog);
            _brake = new BrakeScenePicture(_brakeSurface, catalog);
            _brakeSecond = isCalm ? BrakeScene.Length : 0f;
            SetBoxShown(false);
            _nextText.Set(_text.Get("ui.dialogue.next"));
            DrawBrake();
        }

        private void CloseBrake()
        {
            if (_brake == null)
            {
                return;
            }
            _brake.Dispose();
            _brake = null;
            Destroy(_brakeSurface.gameObject);
            SetBoxShown(true);
        }

        private void DrawBrake()
        {
            var canvas = _brakeSurface.canvas;
            _brake.Draw(_brakeSecond, _brakeSurface.rectTransform.rect.size * (canvas != null ? canvas.scaleFactor : 1f));
            _next.gameObject.SetActive(_brakeSecond >= BrakeScene.StillFrom);
        }

        private void SetBoxShown(bool isShown)
        {
            _line.transform.parent.GetComponent<Image>().enabled = isShown;
            _speaker.transform.parent.gameObject.SetActive(isShown);
            _line.gameObject.SetActive(isShown);
            _portrait.gameObject.SetActive(isShown);
            _picture.gameObject.SetActive(isShown);
            _skip.gameObject.SetActive(isShown);
        }

        // The box steps aside while the ship flies; it still takes the click that skips the flight.
        private void SetHidden(bool isHidden)
        {
            GetComponent<CanvasGroup>().alpha = isHidden ? 0f : 1f;
        }

        private void EndFlight()
        {
            _backdrop.SkipFlight();
            _timeLeft = 0f;
            _isWaitingForLine = false;
            SetHidden(false);
            Show();
        }

        private void OnDestroy()
        {
            CloseBackdrop();
            if (IsOpen)
            {
                Tell(null, null, null);
            }
        }

        protected override bool OnBack()
        {
            Finish();
            return true;
        }

        // E stands on the button; Submit and clicks reach it through the event system.
        private void Update()
        {
            if (!IsOpen || Panels.Top != this || _script == null)
            {
                return;
            }
            if (_brake != null)
            {
                _brakeSecond = Mathf.Min(_brakeSecond + Time.unscaledDeltaTime, BrakeScene.Length);
                DrawBrake();
            }
            if (_timeLeft > 0f)
            {
                _timeLeft -= Time.unscaledDeltaTime;
                if (_timeLeft <= 0f)
                {
                    if (_isWaitingForLine)
                    {
                        _isWaitingForLine = false;
                        SetHidden(false);
                        Show();
                    }
                    else
                    {
                        MoveNext();
                    }
                }
            }
            else if (!_script.IsWakeUp && Services.TryGet(out IGameInput input) && input.WasPressed(InputCommand.NextPage))
            {
                Advance();
            }
        }

        private void Advance()
        {
            // The first click goes to the last picture, the next one closes.
            if (_script != null && _brake != null)
            {
                if (_brakeSecond < BrakeScene.Length)
                {
                    _brakeSecond = BrakeScene.Length;
                    DrawBrake();
                }
                else
                {
                    Finish();
                }
                return;
            }
            if (_script != null && _isWaitingForLine && _backdrop != null && _backdrop.IsFlying)
            {
                EndFlight();
                return;
            }
            if (_script == null || _isWaitingForLine)
            {
                return;
            }
            if (_script.IsWakeUp)
            {
                Finish();
                return;
            }
            MoveNext();
        }

        private void MoveNext()
        {
            UiSounds.Cue(UiCue.DialogueAdvanced);
            EventBus<DialogueAdvancedEvent>.Publish(new DialogueAdvancedEvent(_script.Current?.LineId));
            if (_script.Advance())
            {
                _timeLeft = _script.PauseBeforeLine;
                if (_backdrop != null && _script.Current?.LineId == FlightLine && Services.TryGet<IVipTrade>(out var vip))
                {
                    _backdrop.Fly(vip.ElonkoFlightLaps);
                    _timeLeft = VipFlight.LapSeconds * vip.ElonkoFlightLaps;
                    SetHidden(true);
                }
                _isWaitingForLine = _timeLeft > 0f;
                if (_isWaitingForLine)
                {
                    _speaker.Set(null);
                    _line.Set(null);
                    _next.gameObject.SetActive(false);
                    _skip.gameObject.SetActive(false);
                    Tell(null, null, null);
                }
                else
                {
                    Show();
                }
            }
            else
            {
                Finish();
            }
        }

        private void Show()
        {
            var line = _script.Current;
            if (line == null)
            {
                Finish();
                return;
            }
            Set(_picture, _script.SceneId != null ? "scene/" + _script.SceneId : null);
            Set(_portrait, line.PortraitId);
            _speaker.Set(_text.Get("speaker." + line.SpeakerId));
            var words = _text.Get("line." + line.LineId);
            _line.Set(words);
            _nextText.Set(_text.Get(_script.IsLast ? "ui.dialogue.done" : "ui.dialogue.next"));
            _next.gameObject.SetActive(!_script.IsWakeUp);
            _skip.gameObject.SetActive(true);
            Tell(_script.SceneId, line.LineId, line.SpeakerId);
            if (_script.IsWakeUp)
            {
                var hasVoice = Services.TryGet<IAudioLevels>(out var levels) && levels.MasterVolume > 0 && levels.VoiceVolume > 0;
                _timeLeft = _script.WakeLineSeconds(words.Length, hasVoice);
                if (_script.IsLast)
                {
                    _timeLeft += DialogueScript.WakeExitDelay;
                }
            }
        }

        // Its voice follows the line on screen.
        private static void Tell(string sceneId, string lineId, string speakerId)
        {
            EventBus<DialogueLineShownEvent>.Publish(new DialogueLineShownEvent(sceneId, lineId, speakerId));
        }

        private void Finish()
        {
            if (_script == null || (Services.TryGet<ITrade>(out var trade) && trade.Session != null))
            {
                return;
            }
            var sceneId = _script.SceneId;
            var wasWakeUp = _script.IsWakeUp;
            _script = null;
            Panels.Close(this);
            if (sceneId != null)
            {
                if (Services.TryGet<UiInbox>(out var inbox) && inbox.ActiveDialogue?.SceneId == sceneId)
                {
                    inbox.ActiveDialogue = null;
                }
                Services.Get<IStory>().RememberSceneFinished(sceneId);
                Services.Get<IRequestChannel>().Send(new FinishSceneRequest { SceneId = sceneId });
            }
            if (wasWakeUp)
            {
                EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(new TextRef("ui.chapter.awake"), NoticeKind.Good));
            }
        }

        private void Set(Image image, string id)
        {
            var sprite = UiIcons.Find(_theme, id);
            image.sprite = sprite;
            image.enabled = sprite != null;
        }
    }
}

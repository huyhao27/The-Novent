using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Story;
using Novent.UI.Screens;
using Novent.UI.Theme;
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
            _script = new DialogueScript(Services.Get<IContentDatabase>(), sceneId);
        }

        /// <summary>Call before the panel opens: one line of small talk.</summary>
        public void Say(string speakerId, string lineId)
        {
            _script = new DialogueScript(speakerId, lineId);
        }

        protected override void OnOpened()
        {
            _text ??= new UiText(Services.Get<IGameText>());
            Show();
        }

        protected override void OnClosed()
        {
            Tell(null, null, null);
        }

        private void OnDestroy()
        {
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
            if (IsOpen && Panels.Top == this && Services.TryGet(out IGameInput input)
                && input.WasPressed(InputCommand.NextPage))
            {
                Advance();
            }
        }

        private void Advance()
        {
            if (_script == null)
            {
                return;
            }
            UiSounds.Cue(UiCue.DialogueAdvanced);
            EventBus<DialogueAdvancedEvent>.Publish(new DialogueAdvancedEvent(_script.Current?.LineId));
            if (_script.Advance())
            {
                Show();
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
            _line.Set(_text.Get("line." + line.LineId));
            _nextText.Set(_text.Get(_script.IsLast ? "ui.dialogue.done" : "ui.dialogue.next"));
            _skip.gameObject.SetActive(!_script.IsLast);
            Tell(_script.SceneId, line.LineId, line.SpeakerId);
        }

        // Its voice follows the line on screen.
        private static void Tell(string sceneId, string lineId, string speakerId)
        {
            EventBus<DialogueLineShownEvent>.Publish(new DialogueLineShownEvent(sceneId, lineId, speakerId));
        }

        private void Finish()
        {
            if (_script == null)
            {
                return;
            }
            var sceneId = _script.SceneId;
            _script = null;
            Panels.Close(this);
            if (sceneId != null)
            {
                Services.Get<IRequestChannel>().Send(new FinishSceneRequest { SceneId = sceneId });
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

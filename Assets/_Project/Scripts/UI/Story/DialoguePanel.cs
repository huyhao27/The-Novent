using System;
using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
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

        /// <summary>The scene was read or skipped to the end.</summary>
        public event Action<string> Finished;

        private void Awake()
        {
            _next.onClick.AddListener(Advance);
            _anywhere.onClick.AddListener(Advance);
            _skip.onClick.AddListener(Finish);
        }

        /// <summary>Call before the panel opens.</summary>
        public void Play(string sceneId)
        {
            _script = new DialogueScript(Services.Get<IContentDatabase>(), sceneId);
        }

        protected override void OnOpened()
        {
            _text ??= new UiText(Services.Get<IGameText>());
            Show();
        }

        protected override bool OnBack()
        {
            Finish();
            return true;
        }

        private void Advance()
        {
            if (_script == null)
            {
                return;
            }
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
            Set(_picture, "scene/" + _script.SceneId);
            Set(_portrait, line.PortraitId);
            _speaker.Set(_text.Get("speaker." + line.SpeakerId));
            _line.Set(_text.Get("line." + line.LineId));
            _nextText.Set(_text.Get(_script.IsLast ? "ui.dialogue.done" : "ui.dialogue.next"));
            _skip.gameObject.SetActive(!_script.IsLast);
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
            Services.Get<IRequestChannel>().Send(new FinishSceneRequest { SceneId = sceneId });
            Finished?.Invoke(sceneId);
        }

        private void Set(Image image, string id)
        {
            var sprite = UiIcons.Find(_theme, id);
            image.sprite = sprite;
            image.enabled = sprite != null;
        }
    }
}

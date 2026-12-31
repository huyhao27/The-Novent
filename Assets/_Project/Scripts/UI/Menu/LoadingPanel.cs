using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Session;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    /// <summary>
    /// Covers the menu while a session starts. Success replaces the whole scene; failure says why
    /// and leads back to the menu.
    /// </summary>
    public sealed class LoadingPanel : Panel
    {
        [SerializeField] private ThemedText _message;
        [SerializeField] private RectTransform _spinner;
        [SerializeField] private Button _cancel;

        [Tooltip("Degrees per second.")]
        [SerializeField] private float _spinSpeed = 180f;

        private UiText _text;
        private WorldStarter _starter;
        private bool _hasFailed;

        private void Awake()
        {
            _cancel.onClick.AddListener(Leave);
        }

        private void Update()
        {
            if (IsOpen && !_hasFailed)
            {
                _spinner.Rotate(0f, 0f, -_spinSpeed * Time.unscaledDeltaTime);
            }
        }

        private void OnDestroy()
        {
            if (_starter != null)
            {
                _starter.Failed -= HandleFailed;
            }
        }

        protected override void OnOpened()
        {
            _text ??= new UiText(Services.Get<IGameText>());
            if (_starter == null)
            {
                _starter = Services.Get<WorldStarter>();
                _starter.Failed += HandleFailed;
            }
            _hasFailed = false;
            _spinner.gameObject.SetActive(true);
            _message.Set(_text.Get("ui.loading.opening"));
            // A direct join to a bad address fails before this panel is even open.
            var status = Services.Get<ISessionLauncher>().Status;
            if (status.State == SessionState.Failed)
            {
                HandleFailed(status.Error);
            }
        }

        protected override bool OnBack()
        {
            Leave();
            return true;
        }

        private void HandleFailed(SessionError error)
        {
            _hasFailed = true;
            _spinner.gameObject.SetActive(false);
            _message.Set(SessionErrorText.ToPlayerText(error, Services.Get<IGameText>()));
        }

        private void Leave()
        {
            if (!_hasFailed)
            {
                _starter.Cancel();
            }
            Panels.Close(this);
        }
    }
}

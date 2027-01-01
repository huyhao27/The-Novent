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
        private const string PicturePath = "Splash/tai";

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
            ShowPicture();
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

        // The picture covers any window shape: it grows past the narrower side instead of leaving bars.
        private void ShowPicture()
        {
            var texture = Resources.Load<Texture2D>(PicturePath);
            if (texture == null)
            {
                return;
            }
            var picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
            picture.transform.SetParent(transform, false);
            // Over the opaque backdrop, under everything else.
            var backdrop = transform.Find("Backdrop");
            picture.transform.SetSiblingIndex(backdrop != null ? backdrop.GetSiblingIndex() + 1 : 0);
            picture.texture = texture;
            picture.raycastTarget = false;
            var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)texture.width / texture.height;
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

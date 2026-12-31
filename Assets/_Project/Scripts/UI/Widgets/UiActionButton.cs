using System;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Novent.UI.Widgets
{
    /// <summary>A button that shows why it cannot be pressed.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class UiActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private ThemedText _label;

        [Tooltip("Optional text beside the button; hidden while the button works.")]
        [SerializeField] private ThemedText _reason;

        [SerializeField] private ThemedButton _skin;

        [Tooltip("Sprite family while the action is harmless; dangerous ones use ButtonWarning.")]
        [SerializeField] private string _family = "ButtonSecondary";

        [SerializeField] private ColorRole _color = ColorRole.Cell;

        [Tooltip("Optional bar on the button, for an action that fills something while held.")]
        [SerializeField] private UiGauge _progress;

        private Button _button;
        private ActionModel _action;
        private IScreenHost _host;
        private Action _releaseHold;
        private int _releaseFrame = -1;
        private bool _isHoldPress;

        public bool IsUsable => gameObject.activeInHierarchy && _action != null && _action.IsEnabled;

        private Button Button
        {
            get
            {
                if (_button == null)
                {
                    _button = GetComponent<Button>();
                    _button.onClick.AddListener(HandleClicked);
                }
                return _button;
            }
        }

        public void Bind(ActionModel action, IScreenHost host)
        {
            _action = action;
            _host = host;
            gameObject.SetActive(action != null);
            if (_reason != null)
            {
                _reason.SetOrHide(action != null && !action.IsEnabled ? action.Reason : null);
            }
            if (action == null)
            {
                return;
            }
            _label.Set(action.Text);
            if (_progress != null)
            {
                _progress.SetVisible(action.Progress != null);
                ShowProgress();
            }
            Button.interactable = action.IsEnabled;
            UiSounds.MarkShortOfTally(Button, action.IsShortOfTally);
            if (_skin != null)
            {
                _skin.SetFamily(action.IsDangerous ? "ButtonWarning" : _family, action.IsDangerous ? ColorRole.Danger : _color);
            }
        }

        private void Update()
        {
            ShowProgress();
        }

        private void ShowProgress()
        {
            if (_progress != null && _action?.Progress != null)
            {
                _progress.SetRatio(_action.Progress());
            }
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !IsUsable || _action.PointerHeld == null)
            {
                return;
            }
            _isHoldPress = true;
            _releaseHold = _action.PointerReleased;
            _action.PointerHeld();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && _isHoldPress)
            {
                _isHoldPress = false;
                _releaseFrame = Time.frameCount;
                ReleaseHold();
            }
        }

        public void OnPointerExit(PointerEventData e) => ReleaseHold();

        private void OnDisable()
        {
            _isHoldPress = false;
            ReleaseHold();
        }

        private void ReleaseHold()
        {
            var release = _releaseHold;
            _releaseHold = null;
            release?.Invoke();
        }

        private void HandleClicked()
        {
            if (_releaseFrame == Time.frameCount)
            {
                return;
            }
            _action?.Pressed?.Invoke();
            _host?.Refresh();
        }
    }
}

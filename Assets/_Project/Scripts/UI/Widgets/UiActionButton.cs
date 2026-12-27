using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Widgets
{
    /// <summary>A button that shows why it cannot be pressed.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class UiActionButton : MonoBehaviour
    {
        [SerializeField] private ThemedText _label;

        [Tooltip("Optional text beside the button; hidden while the button works.")]
        [SerializeField] private ThemedText _reason;

        [SerializeField] private ThemedButton _skin;

        [Tooltip("Sprite family while the action is harmless; dangerous ones use ButtonWarning.")]
        [SerializeField] private string _family = "ButtonSecondary";

        [SerializeField] private ColorRole _color = ColorRole.Cell;

        private Button _button;
        private ActionModel _action;
        private IScreenHost _host;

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
            Button.interactable = action.IsEnabled;
            UiSounds.MarkShortOfTally(Button, action.IsShortOfTally);
            if (_skin != null)
            {
                _skin.SetFamily(action.IsDangerous ? "ButtonWarning" : _family, action.IsDangerous ? ColorRole.Danger : _color);
            }
        }

        private void HandleClicked()
        {
            _action?.Pressed?.Invoke();
            _host?.Refresh();
        }
    }
}

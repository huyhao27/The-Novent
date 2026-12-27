using System;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Novent.UI.Port
{
    /// <summary>One module on the diagnosis board: its number and its signal.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ModuleButton : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private SignalWave _wave;

        [Tooltip("1-based, as on the number keys.")]
        [SerializeField, Min(1)] private int _number = 1;

        /// <summary>With the number of the module.</summary>
        public event Action<int> Picked;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(HandleClick);
        }

        public void Show(bool isFaulty, bool isLit, bool isWrong)
        {
            _wave.Show(_number - 1, isFaulty);
            _wave.color = _theme.Color(isWrong ? ColorRole.Danger : isLit ? ColorRole.Accent : ColorRole.Locked);
        }

        private void HandleClick()
        {
            // Kept selected, the next press of the submit key would pick it again.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            Picked?.Invoke(_number);
        }
    }
}

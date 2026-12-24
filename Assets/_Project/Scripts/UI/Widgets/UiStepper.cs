using System;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Novent.UI.Widgets
{
    /// <summary>Minus, value, plus. Left and right on a focused control step it as well.</summary>
    public sealed class UiStepper : MonoBehaviour, IMoveHandler
    {
        [SerializeField] private ThemedText _label;
        [SerializeField] private ThemedText _value;
        [SerializeField] private Button _minus;
        [SerializeField] private Button _plus;

        public event Action<int> Stepped;

        private void Awake()
        {
            _minus.onClick.AddListener(() => Stepped?.Invoke(-1));
            _plus.onClick.AddListener(() => Stepped?.Invoke(1));
        }

        public void Bind(StepperModel model)
        {
            gameObject.SetActive(model != null);
            if (model == null)
            {
                return;
            }
            if (_label != null)
            {
                _label.SetOrHide(model.Label);
            }
            _value.Set(model.Value);
            _minus.interactable = model.CanDecrease;
            _plus.interactable = model.CanIncrease;
        }

        public void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left && _minus.interactable)
            {
                Stepped?.Invoke(-1);
            }
            else if (eventData.moveDir == MoveDirection.Right && _plus.interactable)
            {
                Stepped?.Invoke(1);
            }
        }
    }
}

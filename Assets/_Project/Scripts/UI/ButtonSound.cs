using Novent.Gameplay.Shared.Audio;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Novent.UI
{
    /// <summary>Tells UiSounds what happens to a button. Added at run time by UiSounds, not in prefabs.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISubmitHandler
    {
        private const string PrimaryFamily = "ButtonPrimary";

        private Button _button;
        private ThemedButton _skin;

        public bool IsBack { get; set; }

        public bool IsShortOfTally { get; set; }

        private void Awake()
        {
            _button = GetComponent<Button>();
            TryGetComponent(out _skin);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button.IsInteractable())
            {
                UiSounds.Cue(UiCue.Hover);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                Press();
            }
        }

        public void OnSubmit(BaseEventData eventData)
        {
            Press();
        }

        private void Press()
        {
            if (_button.IsInteractable())
            {
                UiSounds.Cue(IsBack ? UiCue.Back : IsPrimary() ? UiCue.Confirm : UiCue.Press);
            }
            else if (IsShortOfTally)
            {
                UiSounds.Cue(UiCue.NotEnoughTally);
            }
        }

        private bool IsPrimary()
        {
            return _skin != null && _skin.Family == PrimaryFamily;
        }
    }
}

using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    public sealed class MenuButton : Button
    {
        public bool FocusOnHover { get; set; }
        public Action Selected { get; set; }
        public Action Submitted { get; set; }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (FocusOnHover && IsInteractable())
            {
                Select();
            }
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            Selected?.Invoke();
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            if (Submitted == null)
            {
                base.OnSubmit(eventData);
            }
            else if (IsActive() && IsInteractable())
            {
                Submitted();
            }
        }
    }
}

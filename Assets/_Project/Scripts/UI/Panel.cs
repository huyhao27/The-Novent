using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Novent.UI
{
    /// <summary>
    /// Base for every screen and popup. Opened and closed only through PanelService, which keeps
    /// the stack used by Back/Esc. Subclasses put their open/close animation in OnOpened/OnClosed.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class Panel : MonoBehaviour
    {
        [Tooltip("Back/Esc closes this panel. Off for panels that need an explicit choice.")]
        [SerializeField] private bool _closeOnBack = true;

        [SerializeField] private PanelLayer _layer = PanelLayer.Screen;

        [Tooltip("While open, player input goes to the UI only.")]
        [SerializeField] private bool _takesInput = true;

        [Tooltip("While open, the game stands still when playing alone. Never pauses a co-op session.")]
        [SerializeField] private bool _pausesGame = true;

        [Tooltip("Fills the screen, so panels below it go out of sight. Off for boxes that float over another panel.")]
        [SerializeField] private bool _isFullScreen;

        [Tooltip("Control that gets keyboard and gamepad focus when the panel opens.")]
        [SerializeField] private Selectable _firstSelected;

        private CanvasGroup _canvasGroup;
        private GameObject _lastSelected;

        public bool IsOpen { get; private set; }

        public bool CloseOnBack => _closeOnBack;

        public PanelLayer Layer => _layer;

        public virtual bool IsFullScreen => _isFullScreen;

        public bool TakesInput => _takesInput && _layer == PanelLayer.Screen;

        public virtual bool PausesGame => _pausesGame && _layer == PanelLayer.Screen;

        /// <summary>The service that owns this instance; null until PanelService created it.</summary>
        protected PanelService Panels { get; private set; }

        /// <summary>What to focus when the panel opens. Override when it depends on the content.</summary>
        protected virtual GameObject DefaultSelection => _firstSelected != null ? _firstSelected.gameObject : null;

        private CanvasGroup Group
        {
            get
            {
                if (_canvasGroup == null)
                {
                    _canvasGroup = GetComponent<CanvasGroup>();
                }
                return _canvasGroup;
            }
        }

        internal void Attach(PanelService panels)
        {
            Panels = panels;
        }

        internal void Open()
        {
            IsOpen = true;
            _lastSelected = null;
            SetVisible(true);
            OnOpened();
        }

        internal void Close()
        {
            IsOpen = false;
            OnClosed();
            // Last: a panel that tidies up its own alpha must not come back into sight.
            SetVisible(false);
        }

        /// <summary>Out of sight but still open: a HUD under a screen, a panel under a full screen one.</summary>
        internal void SetCovered(bool isCovered)
        {
            if (IsOpen)
            {
                Group.alpha = isCovered ? 0f : 1f;
            }
        }

        internal void HideImmediate()
        {
            IsOpen = false;
            SetVisible(false);
        }

        /// <summary>Lets the panel use Back itself (leave a sub-page, skip a scene). True = handled.</summary>
        internal bool TryHandleBack()
        {
            return OnBack();
        }

        internal void RememberFocus()
        {
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null
                && events.currentSelectedGameObject.transform.IsChildOf(transform))
            {
                _lastSelected = events.currentSelectedGameObject;
            }
        }

        /// <summary>Keyboard and gamepad are stuck once the control they stood on is gone.</summary>
        protected void KeepFocus()
        {
            var events = EventSystem.current;
            if (IsOpen && events != null && Panels.Top == this
                && events.currentSelectedGameObject != null && !events.currentSelectedGameObject.activeInHierarchy)
            {
                TakeFocus();
            }
        }

        /// <summary>For a panel that swaps its whole content while it is open.</summary>
        protected void FocusDefault()
        {
            _lastSelected = null;
            TakeFocus();
        }

        internal void TakeFocus()
        {
            var events = EventSystem.current;
            if (events == null || _layer != PanelLayer.Screen)
            {
                return;
            }
            var hasLast = _lastSelected != null && _lastSelected.activeInHierarchy;
            events.SetSelectedGameObject(hasLast ? _lastSelected : DefaultSelection);
        }

        protected virtual void OnOpened()
        {
        }

        protected virtual void OnClosed()
        {
        }

        protected virtual bool OnBack()
        {
            return false;
        }

        private void SetVisible(bool visible)
        {
            Group.alpha = visible ? 1f : 0f;
            Group.interactable = visible;
            Group.blocksRaycasts = visible;
        }
    }
}

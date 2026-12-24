using System;

namespace Novent.UI.Screens
{
    /// <summary>
    /// The decisions of one screen, without Unity objects: what is listed, in which order, what can
    /// be pressed and why not. It reads contracts and sends requests; it never changes game state.
    /// </summary>
    public abstract class ScreenPresenter
    {
        protected ScreenPresenter(UiText text, IScreenHost host)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Host = host ?? throw new ArgumentNullException(nameof(host));
        }

        protected UiText Text { get; }

        protected IScreenHost Host { get; }

        /// <summary>The screen opens: forget what was selected last time.</summary>
        public virtual void Reset()
        {
        }

        public abstract ScreenModel Build();

        public virtual void SelectTab(string id)
        {
        }

        /// <summary>A list item was focused or clicked.</summary>
        public virtual void Select(string id)
        {
        }

        /// <summary>A list item was clicked, after Select.</summary>
        public virtual void Activate(string id)
        {
        }

        public virtual void ActivateSide(string id)
        {
        }

        public virtual void Step(int delta)
        {
        }

        /// <summary>Back was pressed. True = the presenter used it.</summary>
        public virtual bool Back()
        {
            return false;
        }
    }
}

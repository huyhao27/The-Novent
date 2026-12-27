using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Screens
{
    /// <summary>
    /// Asks before something is lost. "Go back" has the focus, so a stray Enter never confirms.
    /// </summary>
    public sealed class ConfirmPanel : Panel
    {
        [SerializeField] private ThemedText _title;
        [SerializeField] private ThemedText _body;
        [SerializeField] private Button _accept;
        [SerializeField] private ThemedButton _acceptSkin;
        [SerializeField] private ThemedText _acceptText;
        [SerializeField] private Button _cancel;

        private ConfirmModel _question;

        private void Awake()
        {
            _accept.onClick.AddListener(HandleAccepted);
            _cancel.onClick.AddListener(HandleCancelled);
            UiSounds.MarkBack(_cancel);
        }

        public void Ask(ConfirmModel question)
        {
            _question = question;
            _title.Set(question.Title);
            _body.SetOrHide(question.Body);
            _acceptText.Set(question.AcceptText);
            _acceptSkin.SetFamily(
                question.IsDangerous ? "ButtonWarning" : "ButtonPrimary",
                question.IsDangerous ? ColorRole.Danger : ColorRole.Accent);
        }

        private void HandleAccepted()
        {
            var accepted = _question?.Accepted;
            _question = null;
            // Close first: the answer may open another screen, which must end up on top.
            Panels.Close(this);
            accepted?.Invoke();
        }

        private void HandleCancelled()
        {
            _question = null;
            Panels.Close(this);
        }
    }
}

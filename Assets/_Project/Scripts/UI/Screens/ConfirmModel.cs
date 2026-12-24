using System;

namespace Novent.UI.Screens
{
    /// <summary>A question before something that cannot be undone.</summary>
    public sealed class ConfirmModel
    {
        public string Title;
        public string Body;
        public string AcceptText;
        public bool IsDangerous;
        public Action Accepted;
    }
}

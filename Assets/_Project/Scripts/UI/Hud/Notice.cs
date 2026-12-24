using Novent.Gameplay.Shared.Common;

namespace Novent.UI.Hud
{
    /// <summary>One toast that is still on screen.</summary>
    public sealed class Notice
    {
        public string Text;
        public NoticeKind Kind;
        public float SecondsLeft;
    }
}

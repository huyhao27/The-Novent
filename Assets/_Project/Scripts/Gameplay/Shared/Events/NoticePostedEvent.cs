using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A short message for the local player ("Cargo full"). Published on this machine only.</summary>
    public readonly struct NoticePostedEvent
    {
        public NoticePostedEvent(TextRef text, NoticeKind kind = NoticeKind.Info)
        {
            Text = text;
            Kind = kind;
        }

        public TextRef Text { get; }

        public NoticeKind Kind { get; }
    }
}

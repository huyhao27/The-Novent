using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.UI.Screens;

namespace Novent.Tests.UI.Fakes
{
    internal sealed class FakeHost : IScreenHost
    {
        public int Closed;
        public ConfirmModel Question;
        public readonly List<ScreenId> Opened = new();
        public readonly List<TextRef> Notices = new();

        public void Close()
        {
            Closed++;
        }

        public void Open(ScreenId screen)
        {
            Opened.Add(screen);
        }

        public void Confirm(ConfirmModel question)
        {
            Question = question;
        }

        public void Notify(TextRef text)
        {
            Notices.Add(text);
        }

        public void Refresh()
        {
        }
    }
}

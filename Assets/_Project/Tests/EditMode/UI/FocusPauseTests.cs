using Novent.Core.Session;
using Novent.UI.Flow;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class FocusPauseTests
    {
        [TestCase(true, false, SessionMode.Offline, 1, true)]
        [TestCase(true, false, SessionMode.None, 1, true, Description = "A scene started on its own")]
        [TestCase(false, false, SessionMode.Offline, 1, false, Description = "Main menu")]
        [TestCase(true, true, SessionMode.Offline, 1, false, Description = "A panel is open")]
        [TestCase(true, false, SessionMode.Relay, 1, false, Description = "Room open, nobody joined yet")]
        [TestCase(true, false, SessionMode.Direct, 2, false)]
        public void ShouldPause_OnlyInASoloWorldWithNothingOpen(
            bool isInWorld, bool isPanelOpen, SessionMode mode, int players, bool expected)
        {
            Assert.That(FocusPause.ShouldPause(isInWorld, isPanelOpen, mode, players), Is.EqualTo(expected));
        }
    }
}

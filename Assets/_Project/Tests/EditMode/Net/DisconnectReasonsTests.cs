using Novent.Core.Session;
using Novent.Net;
using NUnit.Framework;

namespace Novent.Tests.Net
{
    public class DisconnectReasonsTests
    {
        [TestCase(DisconnectReasons.Offline, SessionError.RoomNotFound)]
        [TestCase(DisconnectReasons.RoomFull, SessionError.RoomFull)]
        [TestCase(DisconnectReasons.VersionMismatch, SessionError.VersionMismatch)]
        public void ToError_KnownReason_MapsToError(string reason, SessionError expected)
        {
            Assert.That(DisconnectReasons.ToError(reason, SessionError.ConnectionFailed), Is.EqualTo(expected));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("transport closed")]
        public void ToError_UnknownReason_UsesFallback(string reason)
        {
            Assert.That(DisconnectReasons.ToError(reason, SessionError.Disconnected), Is.EqualTo(SessionError.Disconnected));
        }
    }
}

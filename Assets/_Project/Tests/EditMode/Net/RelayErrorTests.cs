using System;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Session;
using Novent.Net;
using NUnit.Framework;
using Unity.Services.Relay;

namespace Novent.Tests.Net
{
    public class RelayErrorTests
    {
        [TestCase(RelayExceptionReason.JoinCodeNotFound, SessionError.RoomNotFound)]
        [TestCase(RelayExceptionReason.InvalidRequest, SessionError.RoomNotFound)]
        [TestCase(RelayExceptionReason.RequestTimeOut, SessionError.Timeout)]
        [TestCase(RelayExceptionReason.NetworkError, SessionError.ServiceUnavailable)]
        public void ToSessionError_RelayReason_MapsToMenuError(RelayExceptionReason reason, SessionError expected)
        {
            var exception = new RelayServiceException(reason, "test");

            Assert.That(NgoSessionLauncher.ToSessionError(exception), Is.EqualTo(expected));
        }

        [Test]
        public void ToSessionError_OtherException_IsServiceUnavailable()
        {
            Assert.That(NgoSessionLauncher.ToSessionError(new InvalidOperationException()), Is.EqualTo(SessionError.ServiceUnavailable));
        }

        [Test]
        public void WrongCode_ShowsRoomNotFoundText()
        {
            Assert.That(SessionErrorText.ToPlayerText(SessionError.RoomNotFound), Is.EqualTo("Không tìm thấy phòng"));
        }

        [Test]
        public void EveryError_HasText()
        {
            foreach (SessionError error in Enum.GetValues(typeof(SessionError)))
            {
                if (error != SessionError.None)
                {
                    Assert.That(SessionErrorText.ToPlayerText(error), Is.Not.Empty, error.ToString());
                }
            }
        }
    }
}

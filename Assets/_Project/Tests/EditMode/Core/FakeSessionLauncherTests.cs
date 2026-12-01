using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Core
{
    public class FakeSessionLauncherTests
    {
        private FakeSessionLauncher _launcher;
        private List<SessionStatus> _published;

        [SetUp]
        public void SetUp()
        {
            _launcher = new FakeSessionLauncher();
            _published = new List<SessionStatus>();
            _launcher.StatusChanged += _published.Add;
        }

        [Test]
        public void NewLauncher_IsIdle()
        {
            Assert.That(_launcher.Status.State, Is.EqualTo(SessionState.Idle));
        }

        [Test]
        public void StartOffline_PublishesStartingThenRunningAsHost()
        {
            _launcher.StartOffline(new HostOptions(123));

            Assert.That(_published.ConvertAll(s => s.State), Is.EqualTo(new[] { SessionState.Starting, SessionState.Running }));
            Assert.That(_launcher.Status.Mode, Is.EqualTo(SessionMode.Offline));
            Assert.That(_launcher.Status.IsHost, Is.True);
        }

        [Test]
        public void HostRelay_RunningHasJoinCode()
        {
            _launcher.HostRelay(new HostOptions(1));

            Assert.That(_launcher.Status.State, Is.EqualTo(SessionState.Running));
            Assert.That(_launcher.Status.JoinCode, Is.EqualTo(FakeSessionLauncher.FakeJoinCode));
        }

        [Test]
        public void JoinRelay_KnownCode_RunsAsClient()
        {
            _launcher.JoinRelay(" fake42 ");

            Assert.That(_launcher.Status.State, Is.EqualTo(SessionState.Running));
            Assert.That(_launcher.Status.IsHost, Is.False);
        }

        [Test]
        public void JoinRelay_UnknownCode_FailsWithRoomNotFound()
        {
            _launcher.JoinRelay("WRONG1");

            Assert.That(_launcher.Status.State, Is.EqualTo(SessionState.Failed));
            Assert.That(_launcher.Status.Error, Is.EqualTo(SessionError.RoomNotFound));
        }

        [TestCase("192.168.1.20")]
        [TestCase("localhost")]
        public void JoinDirect_ValidAddress_Runs(string address)
        {
            _launcher.JoinDirect(address);

            Assert.That(_launcher.Status.State, Is.EqualTo(SessionState.Running));
            Assert.That(_launcher.Status.Address, Is.EqualTo(address));
            Assert.That(_launcher.Status.Port, Is.EqualTo(ISessionLauncher.DefaultPort));
        }

        [TestCase("not an ip", (ushort)7777)]
        [TestCase("10.0.0.1", (ushort)0)]
        [TestCase(null, (ushort)7777)]
        public void JoinDirect_InvalidAddress_FailsWithInvalidAddress(string address, ushort port)
        {
            _launcher.JoinDirect(address, port);

            Assert.That(_launcher.Status.Error, Is.EqualTo(SessionError.InvalidAddress));
        }

        [Test]
        public void FailNext_NextStartFails_FollowingStartSucceeds()
        {
            _launcher.FailNext(SessionError.ServiceUnavailable);
            _launcher.HostRelay(new HostOptions(1));

            Assert.That(_launcher.Status.Error, Is.EqualTo(SessionError.ServiceUnavailable));

            _launcher.HostRelay(new HostOptions(1));

            Assert.That(_launcher.Status.State, Is.EqualTo(SessionState.Running));
        }

        [Test]
        public void StartWhileRunning_IsIgnored()
        {
            _launcher.StartOffline(new HostOptions(1));
            _published.Clear();

            LogAssert.Expect(LogType.Warning, new Regex("already Running"));
            _launcher.JoinRelay(FakeSessionLauncher.FakeJoinCode);

            Assert.That(_published, Is.Empty);
            Assert.That(_launcher.Status.Mode, Is.EqualTo(SessionMode.Offline));
        }

        [Test]
        public void Leave_FromRunning_PublishesStoppingThenIdle()
        {
            _launcher.HostDirect(new HostOptions(1));
            _published.Clear();

            _launcher.Leave();

            Assert.That(_published.ConvertAll(s => s.State), Is.EqualTo(new[] { SessionState.Stopping, SessionState.Idle }));
        }

        [TestCase(0, 1)]
        [TestCase(9, HostOptions.MaxPlayersLimit)]
        public void HostOptions_MaxPlayersOutOfRange_IsClamped(int requested, int expected)
        {
            Assert.That(new HostOptions(1, requested).MaxPlayers, Is.EqualTo(expected));
        }

        [Test]
        public void Leave_WhenIdle_PublishesNothing()
        {
            _launcher.Leave();

            Assert.That(_published, Is.Empty);
        }

        [Test]
        public void SimulateDisconnect_WhileRunning_FailsWithDisconnected()
        {
            _launcher.JoinRelay(FakeSessionLauncher.FakeJoinCode);

            _launcher.SimulateDisconnect();

            Assert.That(_launcher.Status.State, Is.EqualTo(SessionState.Failed));
            Assert.That(_launcher.Status.Error, Is.EqualTo(SessionError.Disconnected));
        }
    }
}

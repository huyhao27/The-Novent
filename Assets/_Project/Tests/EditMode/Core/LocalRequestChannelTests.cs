using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core.Requests;
using Novent.Core.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Core
{
    public class LocalRequestChannelTests
    {
        [Serializable]
        private struct PickUpRequest
        {
            public string ItemId;
        }

        [Serializable]
        private struct DropRequest
        {
            public int Slot;
        }

        private sealed class HostSession : INetSession
        {
            public HostSession(PlayerId localPlayer)
            {
                LocalPlayer = localPlayer;
            }

            public bool IsHost => true;
            public PlayerId LocalPlayer { get; }
            public IReadOnlyList<PlayerId> Players => new[] { LocalPlayer };
            public int WorldSeed => 0;
            public event Action<PlayerId> PlayerJoined { add { } remove { } }
            public event Action<PlayerId> PlayerLeft { add { } remove { } }
        }

        private static readonly PlayerId s_hostPlayer = new(7);
        private LocalRequestChannel _channel;

        [SetUp]
        public void SetUp()
        {
            _channel = new LocalRequestChannel(new HostSession(s_hostPlayer));
        }

        [Test]
        public void Send_RunsHandlerWithRequestAndLocalPlayer()
        {
            PlayerId? sender = null;
            PickUpRequest? received = null;
            _channel.Register<PickUpRequest>((from, request) =>
            {
                sender = from;
                received = request;
            });

            _channel.Send(new PickUpRequest { ItemId = "ore_copper" });

            Assert.That(sender, Is.EqualTo(s_hostPlayer));
            Assert.That(received?.ItemId, Is.EqualTo("ore_copper"));
        }

        [Test]
        public void Send_OnlyRunsHandlerOfThatType()
        {
            var dropCalls = 0;
            _channel.Register<PickUpRequest>((_, _) => { });
            _channel.Register<DropRequest>((_, _) => dropCalls++);

            _channel.Send(new PickUpRequest());

            Assert.That(dropCalls, Is.Zero);
        }

        [Test]
        public void Register_SecondHandlerForSameType_Throws()
        {
            _channel.Register<PickUpRequest>((_, _) => { });

            var error = Assert.Throws<InvalidOperationException>(() => _channel.Register<PickUpRequest>((_, _) => { }));

            StringAssert.Contains(nameof(PickUpRequest), error.Message);
        }

        [Test]
        public void Send_WithoutHandler_LogsErrorNamingType()
        {
            LogAssert.Expect(LogType.Error, new Regex(nameof(DropRequest)));

            _channel.Send(new DropRequest());
        }

        [Test]
        public void Unregister_RegisteredHandler_StopsDelivery()
        {
            var calls = 0;
            RequestHandler<PickUpRequest> handler = (_, _) => calls++;
            _channel.Register(handler);

            _channel.Unregister(handler);
            LogAssert.Expect(LogType.Error, new Regex(nameof(PickUpRequest)));
            _channel.Send(new PickUpRequest());

            Assert.That(calls, Is.Zero);
        }

        [Test]
        public void Unregister_OtherHandler_KeepsRegisteredOne()
        {
            var calls = 0;
            _channel.Register<PickUpRequest>((_, _) => calls++);

            _channel.Unregister<PickUpRequest>((_, _) => { });
            _channel.Send(new PickUpRequest());

            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void Send_HandlerThrows_LogsAndDoesNotPropagate()
        {
            _channel.Register<PickUpRequest>((_, _) => throw new InvalidOperationException("boom"));
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            Assert.DoesNotThrow(() => _channel.Send(new PickUpRequest()));
        }
    }
}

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
    public class RequestChannelTests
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

        private static readonly PlayerId s_hostPlayer = new(7);
        private RequestChannel _channel;

        [SetUp]
        public void SetUp()
        {
            _channel = new RequestChannel(() => s_hostPlayer);
        }

        [Test]
        public void Send_WhileClosed_RunsNothing()
        {
            var calls = 0;
            _channel.Register<PickUpRequest>((_, _) => calls++);
            _channel.IsClosed = true;

            _channel.Send(new PickUpRequest { ItemId = "ore_copper" });

            Assert.That(calls, Is.Zero);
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

        private sealed class RecordingForwarder : IRequestForwarder
        {
            public readonly List<object> Forwarded = new();

            public void Forward<TRequest>(TRequest request) where TRequest : struct
            {
                Forwarded.Add(request);
            }
        }

        [Test]
        public void Send_WithForwarder_ForwardsAndDoesNotRunHandler()
        {
            var calls = 0;
            var forwarder = new RecordingForwarder();
            _channel.Register<PickUpRequest>((_, _) => calls++);
            _channel.Forwarder = forwarder;

            _channel.Send(new PickUpRequest { ItemId = "ore_copper" });

            Assert.That(calls, Is.Zero);
            Assert.That(forwarder.Forwarded, Has.Count.EqualTo(1));
        }

        [Test]
        public void DeliverBoxed_RunsHandlerWithRemoteSender()
        {
            var remote = new PlayerId(42);
            PlayerId? sender = null;
            _channel.Register<PickUpRequest>((from, _) => sender = from);

            _channel.DeliverBoxed(remote, new PickUpRequest());

            Assert.That(sender, Is.EqualTo(remote));
        }

        [Test]
        public void Handlers_SurviveForwarderSwitch()
        {
            var calls = 0;
            _channel.Register<PickUpRequest>((_, _) => calls++);
            _channel.Forwarder = new RecordingForwarder();

            _channel.Forwarder = null;
            _channel.Send(new PickUpRequest());

            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void DeliverJson_RegisteredType_RunsHandlerWithThatSender()
        {
            (PlayerId From, string Item)? received = null;
            _channel.Register<PickUpRequest>((from, request) => received = (from, request.ItemId));

            _channel.DeliverJson(new PlayerId(3), typeof(PickUpRequest).FullName, "{\"ItemId\":\"ore_copper\"}");

            Assert.That(received, Is.EqualTo((new PlayerId(3), "ore_copper")));
        }

        [TestCase("System.String", "{}", "no handler")]
        [TestCase("Novent.Tests.Core.RequestChannelTests+PickUpRequest", "{broken", "unreadable")]
        [TestCase("Novent.Tests.Core.RequestChannelTests+PickUpRequest", "", "unreadable")]
        public void DeliverJson_BadMessage_IsDroppedWithAWarning(string typeName, string json, string reason)
        {
            var calls = 0;
            _channel.Register<PickUpRequest>((_, _) => calls++);
            LogAssert.Expect(LogType.Warning, new Regex(reason));

            _channel.DeliverJson(new PlayerId(3), typeName, json);

            Assert.That(calls, Is.Zero);
        }
    }
}

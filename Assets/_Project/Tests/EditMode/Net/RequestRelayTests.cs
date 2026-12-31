using System;
using System.IO;
using System.Reflection;
using System.Text;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Net;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Net
{
    public class RequestRelayTests
    {
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const ulong ClientId = 1;

        private GameObject _root;
        private RequestRelay _relay;
        private Action<ulong> _disconnect;
        private Func<Action<ulong>> _getDisconnect;
        private int _handled;

        [SetUp]
        public void SetUp()
        {
            _handled = 0;
            var requests = new RequestChannel(() => PlayerId.Local);
            requests.Register<SkipPhaseRequest>((_, _) => _handled++);

            // Configure the NGO callback surface without starting a transport. EditMode has no NGO reference.
            var constructor = typeof(RequestRelay).GetConstructors()[0];
            var networkType = constructor.GetParameters()[0].ParameterType;
            _root = new GameObject(nameof(RequestRelayTests));
            var network = _root.AddComponent(networkType);
            var localClient = networkType.GetProperty("LocalClient").GetValue(network);
            var isServer = localClient.GetType().GetProperty("IsServer", InstanceMembers);
            var messaging = networkType.GetProperty("CustomMessagingManager");
            var messagingConstructor = messaging.PropertyType.GetConstructor(
                InstanceMembers, null, new[] { networkType }, null);
            messaging.SetValue(network, messagingConstructor.Invoke(new object[] { network }));

            var connections = networkType.GetField("ConnectionManager", InstanceMembers).GetValue(network);
            var disconnect = connections.GetType().GetField("OnClientDisconnectCallback", InstanceMembers);
            _getDisconnect = () => (Action<ulong>)disconnect.GetValue(connections);
            isServer.SetValue(localClient, true);
            try
            {
                _relay = (RequestRelay)constructor.Invoke(new object[] { network, requests });
            }
            finally
            {
                isServer.SetValue(localClient, false);
            }
            _disconnect = _getDisconnect();
        }

        [TearDown]
        public void TearDown()
        {
            _relay?.Dispose();
            UnityEngine.Object.DestroyImmediate(_root);
        }

        [TestCase(3)]
        [TestCase(18000)]
        public void HandleRequest_InvalidMessageSize_DropsAndWarns(int size)
        {
            LogAssert.Expect(LogType.Warning, $"[Net] Request from client {ClientId} dropped: invalid size.");

            Receive(ClientId, new byte[size]);

            Assert.That(_handled, Is.Zero);
        }

        [TestCase(uint.MaxValue, false)]
        [TestCase(0x40000000u, true)]
        [TestCase(0x3FFFFFFFu, true)]
        [TestCase(4u, true)]
        public void HandleRequest_InvalidStringLength_DropsAndAllowsNextRequest(uint length, bool isJson)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(1u);
            if (isJson)
            {
                WriteString(writer, typeof(SkipPhaseRequest).FullName);
            }
            writer.Write(length);
            writer.Write(0u);
            LogAssert.Expect(LogType.Warning, $"[Net] Request from client {ClientId} dropped: invalid string data.");

            Receive(ClientId, stream.ToArray());
            Assert.That(_handled, Is.Zero);
            Receive(ClientId, ValidRequest(1));

            Assert.That(_handled, Is.EqualTo(1));
        }

        [Test]
        public void Disconnect_ClearsOnlyTheDepartingClientsSerial()
        {
            const ulong otherClientId = 2;
            Receive(ClientId, ValidRequest(5));
            Receive(otherClientId, ValidRequest(5));

            _disconnect(ClientId);
            Receive(ClientId, ValidRequest(1));
            LogAssert.Expect(LogType.Warning,
                $"[Net] {typeof(SkipPhaseRequest).FullName} #1 from client {otherClientId} dropped: already handled.");
            Receive(otherClientId, ValidRequest(1));

            Assert.That(_handled, Is.EqualTo(3));
        }

        [Test]
        public void Dispose_UnsubscribesFromDisconnect()
        {
            Assert.That(_disconnect, Is.Not.Null);

            _relay.Dispose();

            Assert.That(_getDisconnect(), Is.Null);
        }

        private void Receive(ulong senderId, byte[] packet)
        {
            var handle = typeof(RequestRelay).GetMethod("HandleRequest", InstanceMembers);
            var readerType = handle.GetParameters()[1].ParameterType;
            using var reader = (IDisposable)Activator.CreateInstance(
                readerType, packet, Allocator.Temp, -1, 0);
            handle.Invoke(_relay, new object[] { senderId, reader });
        }

        private static byte[] ValidRequest(uint serial)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(serial);
            WriteString(writer, typeof(SkipPhaseRequest).FullName);
            WriteString(writer, "{\"Day\":1,\"Phase\":1}");
            return stream.ToArray();
        }

        private static void WriteString(BinaryWriter writer, string value)
        {
            writer.Write((uint)value.Length);
            writer.Write(Encoding.Unicode.GetBytes(value));
        }
    }
}

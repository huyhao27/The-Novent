using System;
using System.IO;
using System.Reflection;
using System.Text;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Shop;
using Novent.Tests.Gameplay.Chapter;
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
        private RequestChannel _requests;
        // Who sits behind a connection: 11 is player 1 back on a new one.
        private static PlayerId PlayerOf(ulong connection) => new(connection % 10);

        private int _handled;

        [SetUp]
        public void SetUp()
        {
            _handled = 0;
            _requests = new RequestChannel(() => PlayerId.Local);
            _requests.Register<SkipPhaseRequest>((_, _) => _handled++);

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

            isServer.SetValue(localClient, true);
            try
            {
                _relay = (RequestRelay)constructor.Invoke(new object[] { network, _requests, (Func<ulong, PlayerId>)PlayerOf, null });
            }
            finally
            {
                isServer.SetValue(localClient, false);
            }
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
            writer.Write(1ul);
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
        public void HandleRequest_PlayerBackOnANewConnection_CarriesTheSerialOn()
        {
            const ulong back = 11;
            const ulong other = 2;
            Receive(ClientId, ValidRequest(5));
            LogAssert.Expect(LogType.Warning,
                $"[Net] {typeof(SkipPhaseRequest).FullName} #5 from client {back} dropped: already handled.");

            Receive(back, ValidRequest(5));
            Receive(back, ValidRequest(6));
            Receive(other, ValidRequest(1));

            Assert.That(_handled, Is.EqualTo(3));
        }

        [Test]
        public void HandleRequest_BuyPacketRepeated_StockAndWalletChangeOnce()
        {
            using var rig = new ChapterRig();
            rig.Cheat(DevCheat.RepairRoom, GameIds.RoomComms);
            rig.Storage.AddTally(1000);
            var guest = rig.Session.Join(ClientId);
            var offer = rig.Content.ShopEntries.Get("SHP-06");
            _requests.Register<BuyRequest>(rig.Requests.Deliver);
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(5ul);
            WriteString(writer, typeof(BuyRequest).FullName);
            WriteString(writer, JsonUtility.ToJson(new BuyRequest { EntryId = offer.Id }));
            var packet = stream.ToArray();
            LogAssert.Expect(LogType.Warning,
                $"[Net] {typeof(BuyRequest).FullName} #5 from client {ClientId} dropped: already handled.");

            Receive(ClientId, packet);
            Receive(ClientId, packet);

            Assert.That(guest, Is.EqualTo(PlayerOf(ClientId)));
            Assert.That(rig.Shop.Remaining(offer.Id), Is.EqualTo(1));
            Assert.That(rig.Storage.Tally, Is.EqualTo(1000 - offer.Price));
            Assert.That(rig.Storage.Count(offer.ItemId), Is.EqualTo(offer.Quantity));
        }

        private void Receive(ulong senderId, byte[] packet)
        {
            var handle = typeof(RequestRelay).GetMethod("HandleRequest", InstanceMembers);
            var readerType = handle.GetParameters()[1].ParameterType;
            using var reader = (IDisposable)Activator.CreateInstance(
                readerType, packet, Allocator.Temp, -1, 0);
            handle.Invoke(_relay, new object[] { senderId, reader });
        }

        private static byte[] ValidRequest(ulong serial)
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

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Net;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Net
{
    /// <summary>A host and a client in one process, talking over a real loopback socket.</summary>
    public class RequestRelayTests
    {
        private const ushort Port = 47771;
        private const float TimeoutSeconds = 10f;

        [Serializable]
        private struct TakeRequest
        {
            public string ItemId;
            public int Count;
        }

        private readonly List<(PlayerId From, TakeRequest Request)> _handled = new();
        private NetworkManager _host;
        private NetworkManager _client;
        private RequestChannel _hostChannel;
        private RequestChannel _clientChannel;
        private RequestRelay _hostRelay;
        private RequestRelay _clientRelay;
        private int _handledOnClient;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _handled.Clear();
            _handledOnClient = 0;
            _host = Create("host");
            _client = Create("client");
            Assert.That(_host.StartHost(), Is.True);
            Assert.That(_client.StartClient(), Is.True);
            yield return Until(() => _client.IsConnectedClient);

            _hostChannel = new RequestChannel(() => new PlayerId(_host.LocalClientId));
            _clientChannel = new RequestChannel(() => new PlayerId(_client.LocalClientId));
            _hostChannel.Register<TakeRequest>((from, request) => _handled.Add((from, request)));
            _clientChannel.Register<TakeRequest>((_, _) => _handledOnClient++);
            _hostRelay = new RequestRelay(_host, _hostChannel);
            _clientRelay = new RequestRelay(_client, _clientChannel);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _clientRelay?.Dispose();
            _hostRelay?.Dispose();
            _client.Shutdown();
            _host.Shutdown();
            yield return Until(() => !_client.ShutdownInProgress && !_host.ShutdownInProgress);
            UnityEngine.Object.Destroy(_client.gameObject);
            UnityEngine.Object.Destroy(_host.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Send_FromClient_RunsOnceOnTheHostAsThatClient()
        {
            _clientChannel.Send(new TakeRequest { ItemId = "RES-101", Count = 2 });
            _clientChannel.Send(new TakeRequest { ItemId = "RES-102", Count = 1 });
            yield return Until(() => _handled.Count >= 2);
            yield return Settle();

            var client = new PlayerId(_client.LocalClientId);
            Assert.That(client, Is.Not.EqualTo(new PlayerId(_host.LocalClientId)));
            Assert.That(_handled, Is.EqualTo(new[]
            {
                (client, new TakeRequest { ItemId = "RES-101", Count = 2 }),
                (client, new TakeRequest { ItemId = "RES-102", Count = 1 })
            }));
            Assert.That(_handledOnClient, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Send_FromHost_StillRunsAtOnce()
        {
            _hostChannel.Send(new TakeRequest { ItemId = "RES-103", Count = 1 });

            Assert.That(_handled.Count, Is.EqualTo(1));
            yield break;
        }

        [UnityTest]
        public IEnumerator SameSerialTwice_IsHandledOnce()
        {
            LogAssert.Expect(LogType.Warning, new Regex("already handled"));
            SendRaw(5, "{\"ItemId\":\"RES-101\",\"Count\":1}");
            SendRaw(5, "{\"ItemId\":\"RES-101\",\"Count\":1}");
            SendRaw(6, "{\"ItemId\":\"RES-104\",\"Count\":1}");
            yield return Until(() => _handled.Count >= 2);
            yield return Settle();

            Assert.That(_handled.ConvertAll(entry => entry.Request.ItemId), Is.EqualTo(new[] { "RES-101", "RES-104" }));
        }

        [UnityTest]
        public IEnumerator Dispose_OnClient_GivesTheChannelBack()
        {
            _clientRelay.Dispose();

            _clientChannel.Send(new TakeRequest { ItemId = "RES-101", Count = 1 });
            yield return Settle();

            Assert.That(_handledOnClient, Is.EqualTo(1));
            Assert.That(_handled, Is.Empty);
        }

        private void SendRaw(ulong serial, string json)
        {
            using var writer = new FastBufferWriter(1024, Allocator.Temp);
            writer.WriteValueSafe(serial);
            writer.WriteValueSafe(typeof(TakeRequest).FullName);
            writer.WriteValueSafe(json);
            _client.CustomMessagingManager.SendNamedMessage(
                "Novent.Request", NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private static NetworkManager Create(string name)
        {
            var root = new GameObject(name);
            var transport = root.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", Port, "127.0.0.1");
            var network = root.AddComponent<NetworkManager>();
            network.NetworkConfig ??= new NetworkConfig();
            network.NetworkConfig.NetworkTransport = transport;
            network.NetworkConfig.EnableSceneManagement = false;
            return network;
        }

        private static IEnumerator Until(Func<bool> isDone)
        {
            var deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!isDone())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Timed out.");
                yield return null;
            }
        }

        // Long enough for a wrongly repeated message to show up.
        private static IEnumerator Settle()
        {
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Player;
using Novent.Net;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Net
{
    /// <summary>A host and a client in one process telling each other where they are.</summary>
    public class CrewRelayTests
    {
        private const ushort Port = 47772;
        private const float TimeoutSeconds = 10f;

        private sealed class Mirror : ICrewMirror, ITripMirror, ITripSynced
        {
            public CrewSample Local;
            public TripHeader Trip;
            public readonly List<CrewSample> Others = new();

            public CrewSample ReadLocal() => Local;

            public void Apply(IReadOnlyList<CrewSample> others)
            {
                Others.Clear();
                Others.AddRange(others);
            }

            public TripHeader ReadHeader() => Trip;

            public void Follow(in TripHeader header) => Trip = header;

            public int Value;
            public IReadOnlyList<ITripSynced> Synced => new ITripSynced[] { this };
            public string SyncKey => "test";
            public void WriteSync(System.IO.BinaryWriter writer) => writer.Write(Value);
            public void ReadSync(System.IO.BinaryReader reader) => Value = reader.ReadInt32();
        }

        private readonly Mirror _onHost = new();
        private readonly Mirror _onClient = new();
        private NetworkManager _host;
        private NetworkManager _client;
        private CrewRelay _hostRelay;
        private CrewRelay _clientRelay;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _host = Create("crew host");
            _client = Create("crew client");
            Assert.That(_host.StartHost(), Is.True);
            Assert.That(_client.StartClient(), Is.True);
            yield return Until(() => _client.IsConnectedClient);
            _onHost.Local = new CrewSample { Player = _host.LocalClientId, Place = "belt", IsFlying = true,
                Position = new Vector2(1f, 2f), Tool = "TOL-601", Oxygen = 80f };
            _onHost.Trip = new TripHeader { IsRunning = true, TripIndex = 2, Seed = 77u, SceneId = "belt" };
            // A client that names someone else is still itself to the host.
            _onClient.Local = new CrewSample { Player = 999, Place = "belt", IsFlying = true, Position = new Vector2(5f, 6f) };
            _hostRelay = new CrewRelay(_host, () => _onHost, () => _onHost);
            _clientRelay = new CrewRelay(_client, () => _onClient, () => _onClient);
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
        public IEnumerator Ticks_CarryBothPlayersAndTheTrip()
        {
            yield return Until(() => _onHost.Others.Count == 1 && _onClient.Others.Count == 2);

            Assert.That(_onHost.Others[0].Player, Is.EqualTo(_client.LocalClientId));
            Assert.That(_onHost.Others[0].Position, Is.EqualTo(new Vector2(5f, 6f)));
            var host = _onClient.Others[0];
            Assert.That(host.Position, Is.EqualTo(new Vector2(1f, 2f)));
            Assert.That(host.Tool, Is.EqualTo("TOL-601"));
            Assert.That(host.Oxygen, Is.EqualTo(80f));
            Assert.That(_onClient.Trip.Seed, Is.EqualTo(77u));
            Assert.That(_onClient.Trip.SceneId, Is.EqualTo("belt"));
        }

        [UnityTest]
        public IEnumerator Ticks_CarryATripPartAndItsChanges()
        {
            _onHost.Value = 5;
            yield return Until(() => _onClient.Value == 5);

            _onHost.Value = 9;
            yield return Until(() => _onClient.Value == 9);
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

        private static IEnumerator Until(Func<bool> condition)
        {
            var deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "timed out");
                yield return null;
            }
        }
    }
}

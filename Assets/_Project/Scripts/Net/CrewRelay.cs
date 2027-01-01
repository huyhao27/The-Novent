using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Novent.Core;
using Novent.Core.Session;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using UnityEngine;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Player;
using Unity.Collections;
using Unity.Netcode;

namespace Novent.Net
{
    /// <summary>
    /// Every network tick a client tells the host where it is, and the host tells every client where
    /// everyone is and which trip is running. Lost packets do not matter and late joiners need nothing
    /// else: the next tick says it all again.
    /// </summary>
    public sealed class CrewRelay : IDisposable
    {
        private const string UpName = "Novent.Crew";
        private const string DownName = "Novent.CrewAll";
        private const int MaxPlayers = 8;
        private const int BufferSize = 1200;
        private const string SoundName = "Novent.WorldSound";
        private const string StateName = "Novent.Trip";
        // 10 states a second at the default tick, and all of them again every 3 s: a client that
        // was not listening yet, or joined just now, needs nothing else.
        private const int StateEveryTicks = 3;
        private const int ResendEveryTicks = 90;

        private readonly NetworkManager _network;
        private readonly Func<ICrewMirror> _crew;
        private readonly Func<ITripMirror> _trip;
        private readonly Dictionary<ulong, CrewSample> _latest = new();
        private readonly List<CrewSample> _all = new(MaxPlayers);
        private readonly List<CrewSample> _others = new(MaxPlayers);
        private readonly Dictionary<string, byte[]> _sent = new();
        // Client side: states that arrived before this machine's trip was up.
        private readonly Dictionary<string, (int Trip, byte[] Data)> _pending = new();
        private readonly List<string> _applied = new();
        private readonly MemoryStream _stream = new();
        private int _ticks;
        private int _listeners;
        private int _sentStateIndex;

        private readonly Func<ulong, PlayerId> _playerOf;

        public CrewRelay(NetworkManager network, Func<ulong, PlayerId> playerOf = null)
            : this(network,
                () => Services.TryGet<ICrewMirror>(out var crew) ? crew : null,
                () => Services.TryGet<ITripMirror>(out var trip) ? trip : null, playerOf)
        {
        }

        public CrewRelay(NetworkManager network, Func<ICrewMirror> crew, Func<ITripMirror> trip,
            Func<ulong, PlayerId> playerOf = null)
        {
            _playerOf = playerOf ?? (id => new PlayerId(id));
            _network = network != null ? network : throw new ArgumentNullException(nameof(network));
            _crew = crew ?? throw new ArgumentNullException(nameof(crew));
            _trip = trip ?? throw new ArgumentNullException(nameof(trip));
            if (_network.IsServer)
            {
                _network.CustomMessagingManager.RegisterNamedMessageHandler(UpName, HandleUp);
                _network.OnClientDisconnectCallback += ForgetClient;
                EventBus<WorldSoundEvent>.Subscribe(SendSound);
            }
            else
            {
                _network.CustomMessagingManager.RegisterNamedMessageHandler(DownName, HandleDown);
                _network.CustomMessagingManager.RegisterNamedMessageHandler(StateName, HandleState);
                _network.CustomMessagingManager.RegisterNamedMessageHandler(SoundName, HandleSound);
            }
            _network.NetworkTickSystem.Tick += Send;
        }

        public void Dispose()
        {
            if (_network.NetworkTickSystem != null)
            {
                _network.NetworkTickSystem.Tick -= Send;
            }
            _network.OnClientDisconnectCallback -= ForgetClient;
            _network.CustomMessagingManager?.UnregisterNamedMessageHandler(UpName);
            _network.CustomMessagingManager?.UnregisterNamedMessageHandler(DownName);
            _network.CustomMessagingManager?.UnregisterNamedMessageHandler(StateName);
            _network.CustomMessagingManager?.UnregisterNamedMessageHandler(SoundName);
            EventBus<WorldSoundEvent>.Unsubscribe(SendSound);
            _pending.Clear();
            _latest.Clear();
            _others.Clear();
            _crew()?.Apply(_others);
        }

        private void SendSound(WorldSoundEvent cue)
        {
            var clients = _network.ConnectedClientsIds;
            if (clients.Count < 2)
            {
                return;
            }
            using var writer = new FastBufferWriter(192, Allocator.Temp);
            writer.WriteValueSafe(cue.Id, true);
            writer.WriteValueSafe(cue.Place, true);
            writer.WriteValueSafe(cue.Position);
            writer.WriteValueSafe(cue.Volume);
            writer.WriteValueSafe(cue.Pitch);
            writer.WriteValueSafe(cue.FadeSeconds);
            writer.WriteValueSafe(cue.Variant);
            for (var i = 0; i < clients.Count; i++)
            {
                if (clients[i] != NetworkManager.ServerClientId)
                {
                    _network.CustomMessagingManager.SendNamedMessage(SoundName, clients[i], writer,
                        cue.FadeSeconds > 0f ? NetworkDelivery.Unreliable : NetworkDelivery.ReliableSequenced);
                }
            }
        }

        private static void HandleSound(ulong sender, FastBufferReader reader)
        {
            if (sender != NetworkManager.ServerClientId)
            {
                return;
            }
            reader.ReadValueSafe(out string id, true);
            reader.ReadValueSafe(out string place, true);
            reader.ReadValueSafe(out Vector2 position);
            reader.ReadValueSafe(out float volume);
            reader.ReadValueSafe(out float pitch);
            reader.ReadValueSafe(out float fade);
            reader.ReadValueSafe(out int variant);
            EventBus<WorldSoundEvent>.Publish(new WorldSoundEvent(id, place, position, volume, pitch, fade, variant));
        }

        private void Send()
        {
            var crew = _crew();
            if (crew == null)
            {
                return;
            }
            if (_network.IsServer)
            {
                SendDown(crew);
                SendStates();
            }
            else if (_network.IsConnectedClient)
            {
                var writer = new FastBufferWriter(BufferSize, Allocator.Temp);
                try
                {
                    CrewCodec.Write(ref writer, crew.ReadLocal());
                    _network.CustomMessagingManager.SendNamedMessage(
                        UpName, NetworkManager.ServerClientId, writer, NetworkDelivery.UnreliableSequenced);
                }
                finally
                {
                    writer.Dispose();
                }
            }
        }

        private void SendDown(ICrewMirror crew)
        {
            _all.Clear();
            _others.Clear();
            _all.Add(crew.ReadLocal());
            var connected = _network.ConnectedClientsIds;
            for (var i = 0; i < connected.Count; i++)
            {
                if (_latest.TryGetValue(connected[i], out var sample))
                {
                    _all.Add(sample);
                    _others.Add(sample);
                }
            }
            crew.Apply(_others);
            if (connected.Count < 2)
            {
                return;
            }

            var writer = new FastBufferWriter(BufferSize, Allocator.Temp, BufferSize * MaxPlayers);
            try
            {
                var trip = _trip();
                CrewCodec.Write(ref writer, trip != null ? trip.ReadHeader() : new TripHeader());
                writer.WriteValueSafe((byte)_all.Count);
                for (var i = 0; i < _all.Count; i++)
                {
                    CrewCodec.Write(ref writer, _all[i]);
                }
                for (var i = 0; i < connected.Count; i++)
                {
                    if (connected[i] != NetworkManager.ServerClientId)
                    {
                        // Fragmented only when a full room no longer fits one packet.
                        _network.CustomMessagingManager.SendNamedMessage(DownName, connected[i], writer,
                            writer.Length > BufferSize ? NetworkDelivery.ReliableFragmentedSequenced : NetworkDelivery.UnreliableSequenced);
                    }
                }
            }
            finally
            {
                writer.Dispose();
            }
        }

        private void SendStates()
        {
            var connected = _network.ConnectedClientsIds;
            if (connected.Count != _listeners || ++_ticks % ResendEveryTicks == 0)
            {
                _listeners = connected.Count;
                _sent.Clear();
            }
            var trip = _trip();
            if (connected.Count < 2 || _ticks % StateEveryTicks != 0 || trip == null)
            {
                return;
            }
            var header = trip.ReadHeader();
            var stateIndex = header.IsRunning ? header.TripIndex : -header.EndedTripIndex;
            if (_sentStateIndex != stateIndex)
            {
                _sent.Clear();
                _sentStateIndex = stateIndex;
            }
            var parts = trip.Synced;
            for (var i = 0; i < parts.Count; i++)
            {
                var data = Capture(parts[i]);
                if (_sent.TryGetValue(parts[i].SyncKey, out var last) && Same(last, data))
                {
                    continue;
                }
                _sent[parts[i].SyncKey] = data;
                Send(parts[i].SyncKey, stateIndex, data);
            }
        }

        private byte[] Capture(ITripSynced part)
        {
            _stream.SetLength(0);
            using (var writer = new BinaryWriter(_stream, Encoding.UTF8, true))
            {
                part.WriteSync(writer);
            }
            return _stream.ToArray();
        }

        private void Send(string key, int tripIndex, byte[] data)
        {
            var size = sizeof(int) * 2 + FastBufferWriter.GetWriteSize(key, true) + data.Length;
            using var writer = new FastBufferWriter(size, Allocator.Temp);
            writer.WriteValueSafe(tripIndex);
            writer.WriteValueSafe(key, true);
            writer.WriteValueSafe(data.Length);
            writer.WriteBytesSafe(data);
            var connected = _network.ConnectedClientsIds;
            for (var i = 0; i < connected.Count; i++)
            {
                if (connected[i] != NetworkManager.ServerClientId)
                {
                    _network.CustomMessagingManager.SendNamedMessage(
                        StateName, connected[i], writer, NetworkDelivery.ReliableFragmentedSequenced);
                }
            }
        }

        private static bool Same(byte[] a, byte[] b)
        {
            return a.AsSpan().SequenceEqual(b);
        }

        private void HandleState(ulong senderId, FastBufferReader reader)
        {
            if (senderId != NetworkManager.ServerClientId)
            {
                return;
            }
            reader.ReadValueSafe(out int tripIndex);
            reader.ReadValueSafe(out string key, true);
            reader.ReadValueSafe(out int length);
            var data = new byte[length];
            reader.ReadBytesSafe(ref data, length);
            _pending[key] = (tripIndex, data);
            ApplyPending();
        }

        private void ApplyPending()
        {
            var trip = _trip();
            if (trip == null || _pending.Count == 0)
            {
                return;
            }
            var header = trip.ReadHeader();
            var stateIndex = header.IsRunning ? header.TripIndex : -header.EndedTripIndex;
            var parts = trip.Synced;
            _applied.Clear();
            for (var i = 0; i < parts.Count; i++)
            {
                if (_pending.TryGetValue(parts[i].SyncKey, out var state) && state.Trip == stateIndex)
                {
                    using var reader = new BinaryReader(new MemoryStream(state.Data));
                    parts[i].ReadSync(reader);
                    _applied.Add(parts[i].SyncKey);
                }
            }
            foreach (var key in _applied)
            {
                _pending.Remove(key);
            }
        }

        private void ForgetClient(ulong client)
        {
            _latest.Remove(client);
            _sent.Clear();
        }

        // The sender is the connection, never what the message says.
        private void HandleUp(ulong senderId, FastBufferReader reader)
        {
            try
            {
                var sample = CrewCodec.Read(ref reader);
                sample.Player = _playerOf(senderId).Value;
                sample.HeardAt = Time.realtimeSinceStartup;
                _latest[senderId] = sample;
            }
            catch (OverflowException)
            {
                UnityEngine.Debug.LogWarning($"[Net] Crew sample from client {senderId} dropped: too short.");
            }
        }

        private void HandleDown(ulong senderId, FastBufferReader reader)
        {
            if (senderId != NetworkManager.ServerClientId)
            {
                return;
            }
            var header = CrewCodec.ReadTrip(ref reader);
            reader.ReadValueSafe(out byte count);
            _others.Clear();
            for (var i = 0; i < count; i++)
            {
                _others.Add(CrewCodec.Read(ref reader));
            }
            // The trip first: flyers are only drawn once this machine has its own.
            _trip()?.Follow(header);
            ApplyPending();
            _crew()?.Apply(_others);
        }
    }
}

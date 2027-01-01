using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Core.Session;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Novent.Net
{
    /// <summary>
    /// Carries requests from a client to the host for as long as one session lives. A client sends
    /// (serial, type name, JSON); the host takes the sender from the connection, never from the
    /// message, and applies each serial at most once.
    /// </summary>
    public sealed class RequestRelay : IRequestForwarder, IDisposable
    {
        private const string MessageName = "Novent.Request";
        private const string LogPrefix = "[Net]";
        // The largest real request is a trade menu, far below this; anything bigger is a broken client.
        private const int MaxJsonLength = 8192;
        private const int MaxTypeNameLength = 512;
        private const int RequestHeaderSize = sizeof(ulong) + 2 * sizeof(uint);
        private const int MaxRequestSize = RequestHeaderSize + (MaxTypeNameLength + MaxJsonLength) * sizeof(char);

        private readonly NetworkManager _network;
        private readonly RequestChannel _requests;
        private readonly Func<ulong, PlayerId> _playerOf;
        // By player, not by connection: someone who comes back carries the same number on.
        private readonly Dictionary<PlayerId, ulong> _lastSerials = new();
        // Starts from the clock so that it keeps growing after a reconnect or a restarted game.
        private ulong _serial = (ulong)DateTime.UtcNow.Ticks;

        /// <param name="playerOf">Who a connection is; null = the connection id itself.</param>
        public RequestRelay(NetworkManager network, RequestChannel requests, Func<ulong, PlayerId> playerOf = null)
        {
            _playerOf = playerOf ?? (id => new PlayerId(id));
            _network = network != null ? network : throw new ArgumentNullException(nameof(network));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            if (_network.IsServer)
            {
                _network.CustomMessagingManager.RegisterNamedMessageHandler(MessageName, HandleRequest);
            }
            else
            {
                _requests.Forwarder = this;
            }
        }

        public void Forward<TRequest>(TRequest request) where TRequest : struct
        {
            var typeName = typeof(TRequest).FullName;
            var json = JsonUtility.ToJson(request);
            if (!_network.IsConnectedClient || json.Length > MaxJsonLength)
            {
                Debug.LogWarning($"{LogPrefix} {typeName} not sent: {(json.Length > MaxJsonLength ? "too large" : "not connected")}.");
                return;
            }
            using var writer = new FastBufferWriter(
                sizeof(ulong) + FastBufferWriter.GetWriteSize(typeName) + FastBufferWriter.GetWriteSize(json), Allocator.Temp);
            writer.WriteValueSafe(++_serial);
            writer.WriteValueSafe(typeName);
            writer.WriteValueSafe(json);
            // Fragmented: a full trade menu may not fit one packet. Sequenced: hold comes before capture.
            _network.CustomMessagingManager.SendNamedMessage(
                MessageName, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        public void Dispose()
        {
            if (_requests.Forwarder == this)
            {
                _requests.Forwarder = null;
            }
            // Null once the NetworkManager has shut down; its handlers went with it.
            _network.CustomMessagingManager?.UnregisterNamedMessageHandler(MessageName);
        }

        private void HandleRequest(ulong senderId, FastBufferReader reader)
        {
            var size = reader.Length - reader.Position;
            if (size < RequestHeaderSize || size > MaxRequestSize)
            {
                Debug.LogWarning($"{LogPrefix} Request from client {senderId} dropped: invalid size.");
                return;
            }

            reader.ReadValueSafe(out ulong serial);
            var stringsStart = reader.Position;
            if (!TrySkipString(reader, MaxTypeNameLength) || !TrySkipString(reader, MaxJsonLength) ||
                reader.Position != reader.Length)
            {
                Debug.LogWarning($"{LogPrefix} Request from client {senderId} dropped: invalid string data.");
                return;
            }

            reader.Seek(stringsStart);
            reader.ReadValueSafe(out string typeName);
            reader.ReadValueSafe(out string json);
            // Serials only grow and messages arrive in order, so one number per player is enough.
            var sender = _playerOf(senderId);
            if (_lastSerials.TryGetValue(sender, out var last) && serial <= last)
            {
                Debug.LogWarning($"{LogPrefix} {typeName} #{serial} from client {senderId} dropped: already handled.");
                return;
            }
            _lastSerials[sender] = serial;
            _requests.DeliverJson(sender, typeName, json);
        }

        private static bool TrySkipString(FastBufferReader reader, int maxLength)
        {
            if (!reader.TryBeginRead(sizeof(uint)))
            {
                return false;
            }

            // NGO stores a uint character count followed by UTF-16 code units. Bound the count
            // before multiplying because the string reader computes its byte count as an int.
            reader.ReadValueSafe(out uint length);
            var remainingChars = (reader.Length - reader.Position) / sizeof(char);
            if (length > maxLength || length > remainingChars)
            {
                return false;
            }

            reader.Seek(reader.Position + (int)length * sizeof(char));
            return true;
        }
    }
}

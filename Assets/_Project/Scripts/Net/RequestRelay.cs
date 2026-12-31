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

        private readonly NetworkManager _network;
        private readonly RequestChannel _requests;
        private readonly Dictionary<ulong, uint> _lastSerials = new();
        private uint _serial;

        public RequestRelay(NetworkManager network, RequestChannel requests)
        {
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
                sizeof(uint) + FastBufferWriter.GetWriteSize(typeName) + FastBufferWriter.GetWriteSize(json), Allocator.Temp);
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
            reader.ReadValueSafe(out uint serial);
            reader.ReadValueSafe(out string typeName);
            reader.ReadValueSafe(out string json);
            if (json.Length > MaxJsonLength)
            {
                Debug.LogWarning($"{LogPrefix} Request from client {senderId} dropped: too large.");
                return;
            }
            // Serials only grow and messages arrive in order, so one number per client is enough.
            if (_lastSerials.TryGetValue(senderId, out var last) && serial <= last)
            {
                Debug.LogWarning($"{LogPrefix} {typeName} #{serial} from client {senderId} dropped: already handled.");
                return;
            }
            _lastSerials[senderId] = serial;
            _requests.DeliverJson(new PlayerId(senderId), typeName, json);
        }
    }
}

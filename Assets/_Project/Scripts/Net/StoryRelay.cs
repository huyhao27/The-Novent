using System;
using System.IO;
using System.Text;
using Novent.Core;
using Novent.Gameplay.Shared.Story;
using Unity.Collections;
using Unity.Netcode;

namespace Novent.Net
{
    /// <summary>
    /// Keeps the clients' story equal to the host's: sent when it changes, and again every 3 s, so that
    /// a client that joined just now or was not listening yet needs nothing else.
    /// </summary>
    public sealed class StoryRelay : IDisposable
    {
        private const string MessageName = "Novent.Story";
        private const int SendEveryTicks = 3;
        private const int ResendEveryTicks = 90;

        private readonly NetworkManager _network;
        private readonly MemoryStream _stream = new();
        private byte[] _sent;
        private int _ticks;
        private int _listeners;

        public StoryRelay(NetworkManager network)
        {
            _network = network != null ? network : throw new ArgumentNullException(nameof(network));
            if (_network.IsServer)
            {
                _network.NetworkTickSystem.Tick += Send;
                return;
            }
            _network.CustomMessagingManager.RegisterNamedMessageHandler(MessageName, Receive);
            if (Services.TryGet<ISyncedStory>(out var story))
            {
                story.ResetMirror();
            }
        }

        public void Dispose()
        {
            if (_network.NetworkTickSystem != null)
            {
                _network.NetworkTickSystem.Tick -= Send;
            }
            _network.CustomMessagingManager?.UnregisterNamedMessageHandler(MessageName);
        }

        private void Send()
        {
            var connected = _network.ConnectedClientsIds;
            if (connected.Count != _listeners || ++_ticks % ResendEveryTicks == 0)
            {
                _listeners = connected.Count;
                _sent = null;
            }
            if (connected.Count < 2 || _ticks % SendEveryTicks != 0 || !Services.TryGet<ISyncedStory>(out var story))
            {
                return;
            }
            _stream.SetLength(0);
            using (var binary = new BinaryWriter(_stream, Encoding.UTF8, true))
            {
                story.WriteSync(binary);
            }
            var data = _stream.ToArray();
            if (_sent != null && data.AsSpan().SequenceEqual(_sent))
            {
                return;
            }
            _sent = data;

            using var writer = new FastBufferWriter(sizeof(int) + data.Length, Allocator.Temp);
            writer.WriteValueSafe(data.Length);
            writer.WriteBytesSafe(data);
            for (var i = 0; i < connected.Count; i++)
            {
                if (connected[i] != NetworkManager.ServerClientId)
                {
                    _network.CustomMessagingManager.SendNamedMessage(
                        MessageName, connected[i], writer, NetworkDelivery.ReliableFragmentedSequenced);
                }
            }
        }

        private void Receive(ulong senderId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int length);
            var data = new byte[length];
            reader.ReadBytesSafe(ref data, length);
            if (Services.TryGet<ISyncedStory>(out var story))
            {
                using var binary = new BinaryReader(new MemoryStream(data));
                story.ReadSync(binary);
            }
        }
    }
}

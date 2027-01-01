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
        private const string StoryMessage = "Novent.Story";
        private const int SendEveryTicks = 3;
        private const int ResendEveryTicks = 90;

        private readonly NetworkManager _network;
        private readonly string _message;
        private readonly Action<BinaryWriter> _write;
        private readonly Action<BinaryReader> _read;
        private readonly Action _clear;
        private readonly MemoryStream _stream = new();
        private byte[] _sent;
        private int _ticks;
        private int _listeners;

        public StoryRelay(NetworkManager network) : this(network, StoryMessage,
            writer => { if (Services.TryGet<ISyncedStory>(out var story)) story.WriteSync(writer); },
            reader => { if (Services.TryGet<ISyncedStory>(out var story)) story.ReadSync(reader); }, null)
        {
        }

        public StoryRelay(NetworkManager network, string message, Action<BinaryWriter> write,
            Action<BinaryReader> read, Action clear)
        {
            _message = message;
            _write = write;
            _read = read;
            _clear = clear;
            _network = network != null ? network : throw new ArgumentNullException(nameof(network));
            if (_network.IsServer)
            {
                _network.NetworkTickSystem.Tick += Send;
                return;
            }
            _network.CustomMessagingManager.RegisterNamedMessageHandler(_message, Receive);
        }

        public void Dispose()
        {
            if (_network.NetworkTickSystem != null)
            {
                _network.NetworkTickSystem.Tick -= Send;
            }
            _network.CustomMessagingManager?.UnregisterNamedMessageHandler(_message);
            _stream.Dispose();
            if (!_network.IsServer)
            {
                _clear?.Invoke();
            }
        }

        private void Send()
        {
            var connected = _network.ConnectedClientsIds;
            if (connected.Count != _listeners || ++_ticks % ResendEveryTicks == 0)
            {
                _listeners = connected.Count;
                _sent = null;
            }
            if (connected.Count < 2 || _ticks % SendEveryTicks != 0)
            {
                return;
            }
            _stream.SetLength(0);
            using (var binary = new BinaryWriter(_stream, Encoding.UTF8, true))
            {
                _write(binary);
            }
            var data = _stream.ToArray();
            if (data.Length == 0 || (_sent != null && data.AsSpan().SequenceEqual(_sent)))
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
                        _message, connected[i], writer, NetworkDelivery.ReliableFragmentedSequenced);
                }
            }
        }

        private void Receive(ulong senderId, FastBufferReader reader)
        {
            if (senderId != NetworkManager.ServerClientId || !reader.TryBeginRead(sizeof(int)))
            {
                return;
            }
            reader.ReadValueSafe(out int length);
            if (length <= 0 || length != reader.Length - reader.Position)
            {
                return;
            }
            var data = new byte[length];
            reader.ReadBytesSafe(ref data, length);
            using var binary = new BinaryReader(new MemoryStream(data));
            _read(binary);
        }
    }
}

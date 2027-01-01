using System;
using Unity.Netcode;

namespace Novent.Net
{
    /// <summary>Both initial sync and deltas carry a complete station snapshot.</summary>
    internal sealed class StationStateData : NetworkVariableBase
    {
        public string Json { get; private set; } = string.Empty;

        public event Action<string> Changed;

        public void Set(string json)
        {
            if (Json != json)
            {
                Json = json;
                SetDirty(true);
            }
        }

        public override void WriteField(FastBufferWriter writer) => writer.WriteValueSafe(Json);

        public override void WriteDelta(FastBufferWriter writer) => WriteField(writer);

        public override void ReadField(FastBufferReader reader)
        {
            reader.ReadValueSafe(out string json);
            Json = json;
        }

        public override void ReadDelta(FastBufferReader reader, bool keepDirtyDelta)
        {
            var previous = Json;
            ReadField(reader);
            if (keepDirtyDelta)
            {
                SetDirty(true);
            }
            if (Json != previous)
            {
                Changed?.Invoke(Json);
            }
        }
    }
}

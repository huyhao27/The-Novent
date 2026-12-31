using System;
using Unity.Netcode;

namespace Novent.Net
{
    public struct StationOxygenData : INetworkSerializable, IEquatable<StationOxygenData>
    {
        public ulong Player;
        public float Amount;
        public float Capacity;
        public bool IsPumping;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Player);
            serializer.SerializeValue(ref Amount);
            serializer.SerializeValue(ref Capacity);
            serializer.SerializeValue(ref IsPumping);
        }

        public bool Equals(StationOxygenData other)
        {
            return Player == other.Player && Amount.Equals(other.Amount)
                && Capacity.Equals(other.Capacity) && IsPumping == other.IsPumping;
        }
    }
}

using System;
using Unity.Collections;
using Unity.Netcode;

namespace Novent.Net
{
    public struct VipTradeStateData : INetworkSerializable, IEquatable<VipTradeStateData>
    {
        public FixedString64Bytes Scene;
        public FixedString64Bytes Guest;
        public FixedString64Bytes Line;
        public bool IsCoreRecipeUnlocked;
        public bool IsSignRecipeUnlocked;
        public bool HasTrumboSign;
        public int ElonkoFlightLaps;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Scene);
            serializer.SerializeValue(ref Guest);
            serializer.SerializeValue(ref Line);
            serializer.SerializeValue(ref IsCoreRecipeUnlocked);
            serializer.SerializeValue(ref IsSignRecipeUnlocked);
            serializer.SerializeValue(ref HasTrumboSign);
            serializer.SerializeValue(ref ElonkoFlightLaps);
        }

        public bool Equals(VipTradeStateData other)
        {
            return Scene.Equals(other.Scene) && Guest.Equals(other.Guest) && Line.Equals(other.Line)
                && IsCoreRecipeUnlocked == other.IsCoreRecipeUnlocked && IsSignRecipeUnlocked == other.IsSignRecipeUnlocked
                && HasTrumboSign == other.HasTrumboSign && ElonkoFlightLaps == other.ElonkoFlightLaps;
        }
    }
}

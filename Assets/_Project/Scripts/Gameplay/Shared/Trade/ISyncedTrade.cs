using System.IO;

namespace Novent.Gameplay.Shared.Trade
{
    public interface ISyncedTrade
    {
        void WriteSync(BinaryWriter writer);
        void ReadSync(BinaryReader reader);
        void ClearSync();
    }
}

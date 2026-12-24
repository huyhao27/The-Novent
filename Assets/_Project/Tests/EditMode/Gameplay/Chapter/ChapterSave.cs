using Newtonsoft.Json;
using Novent.Gameplay.DayCycle;
using Novent.Gameplay.Equipment;
using Novent.Gameplay.Expedition;
using Novent.Gameplay.Shop;
using Novent.Gameplay.Station;
using Novent.Gameplay.Storage;
using Novent.Gameplay.Story;

namespace Novent.Tests.Gameplay.Chapter
{
    /// <summary>Every section the progression modules save, passed through text like the real file.</summary>
    public sealed class ChapterSave
    {
        public StorageSaveData Storage;
        public StorySaveData Story;
        public StationSaveData Station;
        public EquipmentSaveData Equipment;
        public ShopSaveData Shop;
        public DayCycleSaveData Day;
        public ExpeditionSaveData Expedition;

        public ChapterSave ThroughText()
        {
            return JsonConvert.DeserializeObject<ChapterSave>(JsonConvert.SerializeObject(this));
        }
    }
}

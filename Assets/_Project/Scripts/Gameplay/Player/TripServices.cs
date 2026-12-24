using System;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// Services looked up when a trip starts. Their modules need the flyers themselves, so requiring
    /// them at install would make the modules wait for each other.
    /// </summary>
    public sealed class TripServices
    {
        public Func<ITripMap> Map { get; set; }

        public Func<IHazards> Hazards { get; set; }

        public Func<IEquipment> Equipment { get; set; }

        public Func<IStory> Story { get; set; }
    }
}

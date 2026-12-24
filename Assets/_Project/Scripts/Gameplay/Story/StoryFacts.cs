using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Gameplay.Story
{
    /// <summary>
    /// What the advice lines ask about the rest of the game. Most of these modules need IStory
    /// themselves and install later, so they are looked up when asked; a missing one reads as
    /// "nothing yet".
    /// </summary>
    public sealed class StoryFacts
    {
        private readonly IStorage _storage;
        private readonly IMaterialPlanner _planner;
        private readonly Func<IStation> _station;
        private readonly Func<IEquipment> _equipment;
        private readonly Func<IDayCycle> _day;
        private readonly Func<IExpedition> _expedition;
        private readonly Func<IGear> _gear;

        public StoryFacts(
            IContentDatabase content,
            IStorage storage,
            IMaterialPlanner planner,
            Func<IStation> station,
            Func<IEquipment> equipment,
            Func<IDayCycle> day,
            Func<IExpedition> expedition,
            Func<IGear> gear)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            _day = day ?? throw new ArgumentNullException(nameof(day));
            _expedition = expedition ?? throw new ArgumentNullException(nameof(expedition));
            _gear = gear ?? throw new ArgumentNullException(nameof(gear));
        }

        public IContentDatabase Content { get; }

        public DayPhase Phase => _day()?.Phase ?? DayPhase.Morning;

        public bool HasPowerKey => _equipment()?.Owns(GameIds.PowerKey) ?? false;

        public int Tally => _storage.Tally;

        /// <summary>Weight in the local Cargo; 0 in the station. Changes whenever what is carried does.</summary>
        public int CarriedGrams => Cargo?.UsedGrams ?? 0;

        private ICargo Cargo => _expedition()?.Current != null ? _gear()?.Cargo : null;

        public bool IsWorking(string roomId)
        {
            return _station()?.IsWorking(roomId) ?? false;
        }

        public int Stored(string itemId)
        {
            return _storage.Count(itemId);
        }

        public int Carried(string itemId)
        {
            var cargo = Cargo;
            var count = 0;
            for (var i = 0; cargo != null && i < cargo.Items.Count; i++)
            {
                if (cargo.Items[i].ItemId == itemId)
                {
                    count += cargo.Items[i].Quantity;
                }
            }
            return count;
        }

        public bool CanAfford(IReadOnlyList<ItemAmount> inputs, bool canRefineMissing)
        {
            return _planner.Plan(inputs, 1, canRefineMissing).IsAffordable;
        }
    }
}

using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Map
{
    /// <summary>What opens each door of Station Cinder.</summary>
    internal sealed class CinderDoors
    {
        /// <summary>Between the corridor and the right sleeping bay: the crew's power key.</summary>
        public const string PoweredDoor = "D1";

        /// <summary>Into the engine room: the first order done.</summary>
        public const string EngineRoomDoor = "D2";

        /// <summary>Behind the boss.</summary>
        public const string BossDoor = "D3";

        private readonly IEquipment _equipment;
        private readonly IStory _story;

        public CinderDoors(IEquipment equipment, IStory story)
        {
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            _story = story ?? throw new ArgumentNullException(nameof(story));
        }

        public bool CanOpen(string doorId)
        {
            return doorId switch
            {
                PoweredDoor => _equipment.Owns(GameIds.PowerKey),
                EngineRoomDoor => _story.HasReached(GameIds.MilestoneFirstOrder),
                BossDoor => _story.HasFlag(StoryFlags.BossDefeated),
                _ => false
            };
        }
    }
}

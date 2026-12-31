using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Map
{
    /// <summary>What opens each door of Station Cinder.</summary>
    internal sealed class CinderDoors
    {
        /// <summary>Between the corridor and the right sleeping bay: powered with the crew's key at its post.</summary>
        public const string PoweredDoor = GameIds.PoweredDoor;

        /// <summary>Into the engine room after Linh is rescued and the first order is delivered.</summary>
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
                EngineRoomDoor => _story.HasReached(GameIds.MilestoneFirstOrder) && _story.HasReached(GameIds.MilestoneLinh),
                BossDoor => _story.HasFlag(StoryFlags.BossDefeated),
                _ => false
            };
        }

        /// <summary>
        /// Doors that stand open when the crew comes in. The powered one has to be opened by hand once; worlds
        /// saved before that rule count as opened when Linh is home.
        /// </summary>
        public bool IsOpenOnEntry(string doorId)
        {
            return doorId == PoweredDoor
                ? _story.HasFlag(StoryFlags.DoorPowered) || _story.HasReached(GameIds.MilestoneLinh)
                : CanOpen(doorId);
        }
    }
}

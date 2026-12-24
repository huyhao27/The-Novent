using System;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.StationViews.Dev
{
    /// <summary>Lets Play be pressed in the station scene itself. Does nothing when a world is already open.</summary>
    // Before StationStage reads the world in its Start.
    [DefaultExecutionOrder(-50)]
    public sealed class StationDevStart : MonoBehaviour
    {
        [SerializeField] private string _worldName = "Dev Station";
        [Tooltip("Start a new world on every Play.")]
        [SerializeField] private bool _isFresh;
        [Tooltip("Milestone to jump to, e.g. C1.6; earlier ones are reached too. Empty = none.")]
        [SerializeField] private string _milestoneId = "";
        [Tooltip("Rooms to repair for free, e.g. KH05.")]
        [SerializeField] private string[] _repairedRooms = Array.Empty<string>();

        private void Start()
        {
            if (!DevWorld.TryStart(_worldName, _isFresh))
            {
                return;
            }
            if (!string.IsNullOrEmpty(_milestoneId))
            {
                Cheat(DevCheat.ReachMilestone, _milestoneId);
            }
            foreach (var roomId in _repairedRooms)
            {
                Cheat(DevCheat.RepairRoom, roomId);
            }
        }

        private static void Cheat(DevCheat cheat, string id)
        {
            EventBus<DevCheatEvent>.Publish(new DevCheatEvent(PlayerId.Local,
                new DevCheatRequest { Cheat = cheat, ItemId = id, Amount = 1 }));
        }
    }
}

using System;
using System.Collections;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.TripViews.Dev
{
    /// <summary>
    /// Lets Play be pressed in the Expedition scene itself: opens a throwaway world and starts a trip.
    /// Does nothing when a world is already open.
    /// </summary>
    public sealed class TripDevStart : MonoBehaviour
    {
        [SerializeField] private string _worldName = "Dev Trip";
        [Tooltip("Start a new world on every Play.")]
        [SerializeField] private bool _isFresh = true;
        [Tooltip("Milestone to jump to, e.g. C1.8 for the boss; earlier ones are reached too. Empty = none.")]
        [SerializeField] private string _milestoneId = "";
        [Tooltip("Rooms to repair for free; KH04 opens the way into Cinder.")]
        [SerializeField] private string[] _repairedRooms = { "KH04" };
        [Tooltip("Items to hand out first, e.g. TOL-603.")]
        [SerializeField] private string[] _items = Array.Empty<string>();

        private IEnumerator Start()
        {
            if (!DevWorld.TryStart(_worldName, _isFresh))
            {
                yield break;
            }
            var launcher = Services.Get<ISessionLauncher>();
            while (launcher.Status.State != SessionState.Running)
            {
                if (launcher.Status.State == SessionState.Failed)
                {
                    Debug.LogError($"The dev trip has no session: {launcher.Status.Error}.", this);
                    yield break;
                }
                yield return null;
            }

            if (!string.IsNullOrEmpty(_milestoneId))
            {
                Cheat(DevCheat.ReachMilestone, _milestoneId);
            }
            foreach (var roomId in _repairedRooms)
            {
                Cheat(DevCheat.RepairRoom, roomId);
            }
            foreach (var itemId in _items)
            {
                Cheat(DevCheat.AddItem, itemId);
            }

            // Repairing the mooring takes the rest of the day.
            var day = Services.Get<IDayCycleAuthority>();
            day.Set(day.Day, DayPhase.Morning);

            var verdict = Services.Get<IExpedition>().CheckDepart();
            if (!verdict.IsOk)
            {
                Debug.LogWarning($"The dev trip cannot start: {verdict.Reason.Key}.", this);
                yield break;
            }
            Services.Get<IRequestChannel>().Send(new StartTripRequest());
        }

        private static void Cheat(DevCheat cheat, string id)
        {
            EventBus<DevCheatEvent>.Publish(new DevCheatEvent(Services.Get<INetSession>().LocalPlayer,
                new DevCheatRequest { Cheat = cheat, ItemId = id, Amount = 1 }));
        }
    }
}

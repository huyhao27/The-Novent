using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Station
{
    /// <summary>
    /// Station Ember's rooms. A repair needs its milestone and the exact materials: missing components
    /// are not refined for it, because the workshop is itself one of the rooms.
    /// </summary>
    public sealed class StationService : IStation, IDisposable
    {
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly IStorageAuthority _storage;
        private readonly IMaterialPlanner _planner;
        private readonly IStory _story;
        private readonly IStationAccess _access;
        private readonly HashSet<string> _repaired = new();
        private HashSet<string> _repairable;

        public StationService(
            IContentDatabase content,
            IRequestChannel requests,
            IStorageAuthority storage,
            IMaterialPlanner planner,
            IStory story,
            IStationAccess access)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _access = access ?? throw new ArgumentNullException(nameof(access));
            _requests.Register<RepairRoomRequest>(HandleRepair);
            EventBus<DevCheatEvent>.Subscribe(HandleDevCheat);
        }

        public bool IsWorking(string roomId)
        {
            return !TryGetBroken(roomId, out _);
        }

        public Verdict CheckRepair(string roomId)
        {
            return CheckRepair(roomId, _access.CheckInside(), out _);
        }

        private Verdict CheckRepair(string roomId, Verdict access, out MaterialPlan plan)
        {
            plan = null;
            if (!TryGetBroken(roomId, out var room))
            {
                return Verdict.No("station.already-working");
            }
            if (!access.IsOk)
            {
                return access;
            }
            if (!CanRepair(room))
            {
                return Verdict.No(room.LockedReasonKey);
            }
            plan = PlanRepair(roomId);
            return plan.IsAffordable ? Verdict.Ok : Verdict.No("storage.not-enough");
        }

        public MaterialPlan PlanRepair(string roomId)
        {
            var inputs = TryGetBroken(roomId, out var room)
                ? _content.Recipes.Get(room.RepairRecipeId).Inputs
                : Array.Empty<ItemAmount>();
            return _planner.Plan(inputs, 1, false);
        }

        public StationSaveData Capture()
        {
            return new StationSaveData { RepairedRooms = new List<string>(_repaired) };
        }

        /// <param name="data">Null for a new world: every repairable room is broken.</param>
        public void Restore(StationSaveData data)
        {
            _repairable = null;
            _repaired.Clear();
            if (data != null)
            {
                _repaired.UnionWith(data.RepairedRooms);
            }
        }

        public StationSnapshot CaptureSnapshot()
        {
            var snapshot = new StationSnapshot { Rooms = Capture() };
            foreach (var room in _content.Rooms.All)
            {
                if (room.RepairRecipeId != null && CanRepair(room))
                {
                    snapshot.Repairable.Add(room.Id);
                }
            }
            return snapshot;
        }

        public void ApplySnapshot(StationSnapshot snapshot)
        {
            Restore(snapshot?.Rooms);
            _repairable = snapshot == null ? null : new HashSet<string>(snapshot.Repairable);
        }

        private bool CanRepair(RoomDef room)
        {
            return _repairable?.Contains(room.Id)
                ?? ((room.RequiredMilestoneId == null || _story.HasReached(room.RequiredMilestoneId))
                    && (room.Id != GameIds.RoomEngine || _story.HasReached(GameIds.MilestoneFirstCall)));
        }

        public void Dispose()
        {
            _requests.Unregister<RepairRoomRequest>(HandleRepair);
            EventBus<DevCheatEvent>.Unsubscribe(HandleDevCheat);
        }

        private bool TryGetBroken(string roomId, out RoomDef room)
        {
            room = null;
            return roomId != null && _content.Rooms.TryGet(roomId, out room)
                && room.RepairRecipeId != null && !_repaired.Contains(roomId);
        }

        private void HandleRepair(PlayerId sender, RepairRoomRequest request)
        {
            var verdict = CheckRepair(request.RoomId, _access.CheckInside(sender, request.RoomId), out var plan);
            if (!StationDenial.IsAllowed(sender, verdict))
            {
                return;
            }
            if (!_storage.TryExchange(plan.Taken, 0, commit: () => _repaired.Add(request.RoomId)))
            {
                StationDenial.IsAllowed(sender, Verdict.No("storage.not-enough"));
                return;
            }
            AnnounceRepair(request.RoomId);
        }

        private void HandleDevCheat(DevCheatEvent e)
        {
            if (e.Request.Cheat == DevCheat.RepairRoom && TryGetBroken(e.Request.ItemId, out _))
            {
                _repaired.Add(e.Request.ItemId);
                AnnounceRepair(e.Request.ItemId);
            }
        }

        private void AnnounceRepair(string roomId)
        {
            EventBus<RoomRepairedEvent>.Publish(new RoomRepairedEvent(roomId));
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }
    }
}

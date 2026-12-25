using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Story
{
    /// <summary>
    /// Turns what happens in the game into milestones and flags. Runs on the host only: the events are
    /// published on every machine, the story belongs to the host.
    /// </summary>
    public sealed class StoryTriggers : IDisposable
    {
        private const int PerfectStars = 3;

        private readonly IContentDatabase _content;
        private readonly IStoryAuthority _story;
        private readonly StoryFacts _facts;
        private readonly Func<INetSession> _session;

        // A pod counts once the crew is home: losing the trip leaves the person in Cinder.
        private readonly List<string> _towedPods = new();

        public StoryTriggers(IContentDatabase content, IStoryAuthority story, StoryFacts facts, Func<INetSession> session)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _facts = facts ?? throw new ArgumentNullException(nameof(facts));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            EventBus<RoomRepairedEvent>.Subscribe(HandleRoomRepaired);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<TripSceneChangedEvent>.Subscribe(HandleSceneChanged);
            EventBus<DoorOpenedEvent>.Subscribe(HandleDoorOpened);
            EventBus<PodDeliveredEvent>.Subscribe(HandlePodDelivered);
            EventBus<BossDefeatedEvent>.Subscribe(HandleBossDefeated);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<TradeEndedEvent>.Subscribe(HandleTradeEnded);
            EventBus<DevCheatEvent>.Subscribe(HandleDevCheat);
        }

        private bool IsHost => _session().IsHost;

        public void Dispose()
        {
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRoomRepaired);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<TripSceneChangedEvent>.Unsubscribe(HandleSceneChanged);
            EventBus<DoorOpenedEvent>.Unsubscribe(HandleDoorOpened);
            EventBus<PodDeliveredEvent>.Unsubscribe(HandlePodDelivered);
            EventBus<BossDefeatedEvent>.Unsubscribe(HandleBossDefeated);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<TradeEndedEvent>.Unsubscribe(HandleTradeEnded);
            EventBus<DevCheatEvent>.Unsubscribe(HandleDevCheat);
        }

        private void HandleRoomRepaired(RoomRepairedEvent e)
        {
            if (!IsHost)
            {
                return;
            }
            switch (e.RoomId)
            {
                case GameIds.RoomMooring:
                    Reach(GameIds.MilestoneMoored);
                    break;
                case GameIds.RoomWorkshop:
                    _story.QueueScene(StoryScenes.WorkshopDelivery);
                    Reach(GameIds.MilestoneWorkshop);
                    break;
                case GameIds.RoomComms:
                case GameIds.RoomPort:
                    if (_facts.IsWorking(GameIds.RoomComms) && _facts.IsWorking(GameIds.RoomPort))
                    {
                        Reach(GameIds.MilestoneFirstCall);
                    }
                    break;
                case GameIds.RoomEngine:
                    Reach(GameIds.MilestoneChapterEnd);
                    break;
            }
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            _towedPods.Clear();
        }

        private void HandleSceneChanged(TripSceneChangedEvent e)
        {
            if (IsHost && e.ToSceneId == SceneIds.Cinder && !_story.HasReached(GameIds.MilestoneCinder))
            {
                Reach(GameIds.MilestoneCinder);
                SaveNow();
            }
        }

        // Saved on the spot: a powered door stays open for good.
        private void HandleDoorOpened(DoorOpenedEvent e)
        {
            if (IsHost && e.DoorId == GameIds.PoweredDoor && !_story.HasFlag(StoryFlags.DoorPowered))
            {
                _story.SetFlag(StoryFlags.DoorPowered);
                SaveNow();
            }
        }

        private void HandlePodDelivered(PodDeliveredEvent e)
        {
            if (!_towedPods.Contains(e.PodId))
            {
                _towedPods.Add(e.PodId);
            }
        }

        // Saved on the spot: Scrapmaw is down for good even if the crew does not make it home.
        private void HandleBossDefeated(BossDefeatedEvent e)
        {
            if (IsHost)
            {
                _story.SetFlag(StoryFlags.BossDefeated);
                SaveNow();
            }
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            if (!IsHost || e.Result.Outcome != TripOutcome.Returned)
            {
                _towedPods.Clear();
                return;
            }
            foreach (var item in e.Result.Items)
            {
                if (item.ItemId == GameIds.BossCore)
                {
                    _story.SetFlag(StoryFlags.BossLootHome);
                }
            }
            // Before the pods: Ingrid can only comment on a catch if they were already awake.
            if (_story.HasReached(GameIds.MilestoneIngrid) && !_story.HasFlag(StoryFlags.FirstPerfectCatch)
                && HasPerfectCatch(e.Result))
            {
                _story.SetFlag(StoryFlags.FirstPerfectCatch);
                _story.QueueScene(StoryScenes.PerfectCatch);
            }
            if (_towedPods.Contains(GameIds.PodIngrid))
            {
                Wake(GameIds.MilestoneIngrid, "speaker.ingrid");
            }
            if (_towedPods.Contains(GameIds.PodLinh))
            {
                Wake(GameIds.MilestoneLinh, "speaker.linh");
            }
            _towedPods.Clear();
        }

        private void HandleTradeEnded(TradeEndedEvent e)
        {
            if (IsHost && e.IsOrderDelivered && !_story.HasReached(GameIds.MilestoneFirstOrder))
            {
                Reach(GameIds.MilestoneFirstOrder);
                SaveNow();
            }
        }

        private void HandleDevCheat(DevCheatEvent e)
        {
            var target = e.Request.ItemId;
            if (e.Request.Cheat != DevCheat.ReachMilestone || target == null || !_content.Milestones.TryGet(target, out _))
            {
                return;
            }
            foreach (var milestone in _content.Milestones.All)
            {
                _story.Reach(milestone.Id);
                if (milestone.Id == target)
                {
                    break;
                }
            }
            SaveNow();
        }

        private static bool HasPerfectCatch(TripResult result)
        {
            foreach (var specimen in result.Specimens)
            {
                if (specimen.IsLive && specimen.Stars >= PerfectStars)
                {
                    return true;
                }
            }
            return false;
        }

        private void Reach(string milestoneId)
        {
            if (!_story.HasReached(milestoneId))
            {
                _story.Reach(milestoneId);
                Notify(new TextRef("story.milestone-reached", MilestoneName(milestoneId)));
            }
        }

        private void Wake(string milestoneId, string nameKey)
        {
            if (!_story.HasReached(milestoneId))
            {
                _story.Reach(milestoneId);
                Notify(new TextRef("story.woke-up", new TextRef(nameKey), MilestoneName(milestoneId)));
            }
        }

        private static TextRef MilestoneName(string milestoneId)
        {
            return new TextRef("milestone." + milestoneId);
        }

        private static void Notify(TextRef text)
        {
            EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(text, NoticeKind.Good));
        }

        private static void SaveNow()
        {
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }
    }
}

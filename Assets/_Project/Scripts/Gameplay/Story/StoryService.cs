using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Story
{
    /// <summary>
    /// Milestones, one-time flags and the queue of dialogue scenes, plus the advice lines derived from
    /// them. What makes the story move is in StoryTriggers.
    /// </summary>
    public sealed class StoryService : IStoryAuthority, IStationGuide, ISyncedStory, IDisposable
    {
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly StoryFacts _facts;
        private readonly ObjectiveWriter _objectiveWriter;
        private readonly StationHintWriter _hintWriter;
        private readonly List<ItemNeed> _needs = new();
        private readonly HashSet<string> _reached = new();
        private readonly HashSet<string> _flags = new();
        private readonly List<string> _scenes = new();

        private TextRef _objective;
        private StationHint _hint;
        private bool _isAdviceStale = true;
        private int _adviceGrams;
        private IVipTrade _vip;
        private bool _isMirrored;

        public StoryService(IContentDatabase content, IRequestChannel requests, StoryFacts facts)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _facts = facts ?? throw new ArgumentNullException(nameof(facts));
            _objectiveWriter = new ObjectiveWriter(facts);
            _hintWriter = new StationHintWriter(facts);
            Restore(null);

            _requests.Register<FinishSceneRequest>(HandleFinishScene);
            _requests.Register<FinishChapterRequest>(HandleFinishChapter);
            EventBus<StorageChangedEvent>.Subscribe(HandleStorageChanged);
            EventBus<EquipmentChangedEvent>.Subscribe(HandleEquipmentChanged);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRoomRepaired);
            EventBus<DayPhaseChangedEvent>.Subscribe(HandlePhaseChanged);
            EventBus<LootCollectedEvent>.Subscribe(HandleLootCollected);
        }

        public string CurrentMilestoneId { get; private set; }

        public Func<IVipTrade> VipTrade { private get; set; }

        private IVipTrade Vip => _vip ??= VipTrade?.Invoke();

        public bool HasMainScenes => _scenes.Count > 0;

        public bool HasBlockingVipScenes => HasReached(GameIds.MilestoneLinh)
            ? HasMainScenes : _scenes.Exists(id => id != GameIds.MilestoneFirstOrder);

        public string PendingSceneId => HasMainScenes ? _scenes[0] : Vip?.PendingSceneId;

        public TextRef Objective
        {
            get
            {
                RefreshAdvice();
                return _objective;
            }
        }

        public StationHint Hint
        {
            get
            {
                RefreshAdvice();
                return _hint;
            }
        }

        public IReadOnlyList<ItemNeed> Needs
        {
            get
            {
                // Read on changes only (the HUD listens for them), so it is worked out each time.
                _hintWriter.WriteNeeds(this, _needs);
                return _needs;
            }
        }

        public bool HasReached(string milestoneId)
        {
            return milestoneId != null && _reached.Contains(milestoneId);
        }

        public bool HasFlag(string flag)
        {
            return flag != null && _flags.Contains(flag);
        }

        public void Reach(string milestoneId)
        {
            var milestone = _content.Milestones.Get(milestoneId);
            if (!_reached.Add(milestoneId))
            {
                return;
            }
            FindCurrentMilestone();
            QueueMilestoneScene(milestoneId, milestone.SceneId);
            Announce();
            EventBus<MilestoneReachedEvent>.Publish(new MilestoneReachedEvent(milestoneId));
        }

        public void SetFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag))
            {
                throw new ArgumentException("A flag name is needed.", nameof(flag));
            }
            if (_flags.Add(flag))
            {
                Announce();
            }
        }

        public void QueueScene(string sceneId)
        {
            if (Enqueue(sceneId))
            {
                Announce();
            }
        }

        public StorySaveData Capture()
        {
            return new StorySaveData
            {
                Milestones = new List<string>(_reached),
                Flags = new List<string>(_flags),
                Scenes = new List<string>(_scenes)
            };
        }

        /// <param name="data">Null for a new world: just awake, with the wake-up scene waiting.</param>
        public void Restore(StorySaveData data)
        {
            _reached.Clear();
            _flags.Clear();
            _scenes.Clear();
            if (data == null)
            {
                _reached.Add(GameIds.MilestoneAwake);
                Enqueue(_content.Milestones.Get(GameIds.MilestoneAwake).SceneId);
            }
            else
            {
                _reached.UnionWith(data.Milestones);
                _flags.UnionWith(data.Flags);
                if (HasReached(GameIds.MilestoneFirstOrder) && !HasReached(GameIds.MilestoneLinh))
                {
                    _flags.Add(StoryFlags.TikkoDrawing);
                }
                foreach (var sceneId in data.Scenes)
                {
                    if (sceneId != GameIds.MilestoneFirstOrder || HasReached(GameIds.MilestoneLinh))
                    {
                        Enqueue(sceneId);
                    }
                }
            }
            FindCurrentMilestone();
            Announce();
        }

        public void ResetMirror()
        {
            Restore(new StorySaveData { Milestones = new List<string> { GameIds.MilestoneAwake } });
            _isMirrored = false;
        }

        public void WriteSync(BinaryWriter writer)
        {
            Write(writer, _reached);
            Write(writer, _flags);
            Write(writer, _scenes);
        }

        public void ReadSync(BinaryReader reader)
        {
            var reached = Read(reader);
            var flags = Read(reader);
            var scenes = Read(reader);
            var isNews = _isMirrored;
            _isMirrored = true;
            if (_reached.SetEquals(reached) && _flags.SetEquals(flags) && _scenes.SequenceEqual(scenes))
            {
                return;
            }

            var added = reached.FindAll(id => !_reached.Contains(id));
            _reached.Clear();
            _reached.UnionWith(reached);
            _flags.Clear();
            _flags.UnionWith(flags);
            _scenes.Clear();
            _scenes.AddRange(scenes);
            FindCurrentMilestone();
            Announce();
            // Nothing is announced to someone who has just joined.
            if (!isNews)
            {
                return;
            }
            foreach (var id in added)
            {
                EventBus<MilestoneReachedEvent>.Publish(new MilestoneReachedEvent(id));
                EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(StoryNotices.Reached(id), NoticeKind.Good));
            }
        }

        private static void Write(BinaryWriter writer, IReadOnlyCollection<string> ids)
        {
            writer.Write(ids.Count);
            foreach (var id in ids)
            {
                writer.Write(id);
            }
        }

        private static List<string> Read(BinaryReader reader)
        {
            var count = reader.ReadInt32();
            var ids = new List<string>();
            for (var i = 0; i < count; i++)
            {
                ids.Add(reader.ReadString());
            }
            return ids;
        }

        public void Dispose()
        {
            _requests.Unregister<FinishSceneRequest>(HandleFinishScene);
            _requests.Unregister<FinishChapterRequest>(HandleFinishChapter);
            EventBus<StorageChangedEvent>.Unsubscribe(HandleStorageChanged);
            EventBus<EquipmentChangedEvent>.Unsubscribe(HandleEquipmentChanged);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRoomRepaired);
            EventBus<DayPhaseChangedEvent>.Unsubscribe(HandlePhaseChanged);
            EventBus<LootCollectedEvent>.Unsubscribe(HandleLootCollected);
        }

        private void QueueMilestoneScene(string milestoneId, string sceneId)
        {
            if (milestoneId == GameIds.MilestoneFirstOrder && !HasReached(GameIds.MilestoneLinh))
            {
                _flags.Add(StoryFlags.TikkoDrawing);
                return;
            }
            if (milestoneId == GameIds.MilestoneLinh && HasFlag(StoryFlags.TikkoDrawing))
            {
                sceneId = StoryScenes.LinhAfterFirstOrder;
            }
            if (milestoneId == GameIds.MilestoneMoored)
            {
                sceneId = StoryScenes.BrakeStop;
            }
            Enqueue(sceneId);
        }

        // A scene without lines would block the queue behind an empty dialogue box.
        private bool Enqueue(string sceneId)
        {
            if (sceneId == null || _scenes.Contains(sceneId))
            {
                return false;
            }
            if (sceneId == StoryScenes.BrakeStop)
            {
                _scenes.Add(sceneId);
                return true;
            }
            foreach (var line in _content.Dialogue)
            {
                if (line.SceneId == sceneId)
                {
                    _scenes.Add(sceneId);
                    return true;
                }
            }
            return false;
        }

        private void FindCurrentMilestone()
        {
            CurrentMilestoneId = null;
            foreach (var milestone in _content.Milestones.All)
            {
                if (_reached.Contains(milestone.Id))
                {
                    CurrentMilestoneId = milestone.Id;
                }
            }
        }

        // Written on demand: the HUD reads the line every frame, the facts behind it change rarely.
        private void RefreshAdvice()
        {
            var grams = _facts.CarriedGrams;
            if (!_isAdviceStale && grams == _adviceGrams)
            {
                return;
            }
            _isAdviceStale = false;
            _adviceGrams = grams;
            _objective = _objectiveWriter.Write(this);
            _hint = _hintWriter.Write(this);
        }

        private void Announce()
        {
            _isAdviceStale = true;
            EventBus<StoryChangedEvent>.Publish(new StoryChangedEvent());
        }

        private void HandleStorageChanged(StorageChangedEvent e) => Announce();

        private void HandleEquipmentChanged(EquipmentChangedEvent e) => Announce();

        private void HandleRoomRepaired(RoomRepairedEvent e) => Announce();

        private void HandlePhaseChanged(DayPhaseChangedEvent e) => Announce();

        private void HandleLootCollected(LootCollectedEvent e) => Announce();

        private void HandleFinishScene(PlayerId sender, FinishSceneRequest request)
        {
            // Only the scene on top: two players closing the same dialogue must not skip the next one.
            if (PendingSceneId == null || request.SceneId != PendingSceneId)
            {
                return;
            }
            var vip = Vip;
            if (HasMainScenes)
            {
                _scenes.RemoveAt(0);
                vip?.MainSceneFinished();
            }
            else if (vip?.TryFinishScene(request.SceneId) != true)
            {
                return;
            }
            Announce();
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }

        private void HandleFinishChapter(PlayerId sender, FinishChapterRequest request)
        {
            if (HasReached(GameIds.MilestoneChapterEnd) && !HasFlag(StoryFlags.ChapterEndSeen))
            {
                SetFlag(StoryFlags.ChapterEndSeen);
                EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
            }
        }
    }
}

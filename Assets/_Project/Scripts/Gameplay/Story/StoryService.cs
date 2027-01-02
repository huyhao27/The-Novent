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
        private readonly Func<INetSession> _session;
        private readonly Func<bool> _isTrading;
        private readonly Func<PlayerId, bool> _canRead;
        private readonly ObjectiveWriter _objectiveWriter;
        private readonly StationHintWriter _hintWriter;
        private readonly List<ItemNeed> _needs = new();
        private readonly HashSet<string> _reached = new();
        private readonly HashSet<string> _flags = new();
        private readonly List<string> _scenes = new();
        private readonly SceneQueue _hostScenes = new();
        // PlayerId belongs to the profile's seat book, so reconnecting with a new connection keeps this queue.
        private readonly Dictionary<PlayerId, SceneQueue> _guestScenes = new();
        private readonly HashSet<PlayerId> _chapterEndAudience = new();
        private readonly HashSet<string> _finishedOnGuest = new();
        private INetSession _hostSession;
        private string _worldStoryId;
        private string _mirrorStoryId;
        private string _mirrorScene;
        private bool _hasMirrorChapterEnd;
        private bool _hasFinishedMirrorChapterEnd;

        private sealed class SceneQueue
        {
            private readonly List<(string Id, bool IsVip)> _pending = new();
            private readonly HashSet<string> _offered = new();

            public (string Id, bool IsVip) Next(bool isSolo = false)
            {
                if (_pending.Count == 0)
                {
                    return default;
                }
                if (isSolo)
                {
                    var main = _pending.FindIndex(scene => !scene.IsVip);
                    if (main >= 0)
                    {
                        return _pending[main];
                    }
                }
                return _pending[0];
            }

            public bool HasOffered(string id) => _offered.Contains(id);

            public void Add(string id, bool isVip)
            {
                if (_offered.Add(id))
                {
                    _pending.Add((id, isVip));
                }
            }

            public void Remove(string id) => _pending.RemoveAll(scene => scene.Id == id);

            /// <summary>Put off unread: the same scene may be offered again on a later day.</summary>
            public void Withdraw(string id)
            {
                Remove(id);
                _offered.Remove(id);
            }

            public void Clear()
            {
                _pending.Clear();
                _offered.Clear();
            }
        }

        private TextRef _objective;
        private StationHint _hint;
        private bool _isAdviceStale = true;
        private int _adviceGrams;
        private IVipTrade _vip;
        private bool _isMirrored;

        public StoryService(IContentDatabase content, IRequestChannel requests, StoryFacts facts,
            Func<INetSession> session = null, Func<bool> isTrading = null, Func<PlayerId, bool> canRead = null)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _facts = facts ?? throw new ArgumentNullException(nameof(facts));
            _session = session ?? (() => null);
            _isTrading = isTrading ?? (() => false);
            _canRead = canRead ?? (_ => true);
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

        private bool IsHost => _session()?.IsHost != false;

        public string PendingSceneId
        {
            get
            {
                if (!IsHost || _isMirrored)
                {
                    return _finishedOnGuest.Contains(_mirrorScene) ? null : _mirrorScene;
                }
                var session = RefreshAudience();
                RestoreHostVipScene();
                return _hostScenes.Next(INetSession.IsAlone(session) && _guestScenes.Count == 0).Id;
            }
        }

        public string DialogueSessionId
        {
            get
            {
                if (!IsHost || _isMirrored)
                {
                    return _mirrorStoryId;
                }
                RefreshAudience();
                return _worldStoryId;
            }
        }

        public bool HasPendingChapterEnd => !IsHost || _isMirrored ? _hasMirrorChapterEnd && !_hasFinishedMirrorChapterEnd
            : HasReached(GameIds.MilestoneChapterEnd)
                && _chapterEndAudience.Contains(_session()?.LocalPlayer ?? PlayerId.Local);

        public void RememberSceneFinished(string sceneId)
        {
            if (!IsHost && sceneId == _mirrorScene)
            {
                _finishedOnGuest.Add(sceneId);
            }
        }

        public void RememberChapterEndFinished()
        {
            if (!IsHost && _hasMirrorChapterEnd)
            {
                _hasFinishedMirrorChapterEnd = true;
            }
        }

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
            if (!IsHost)
            {
                return;
            }
            var milestone = _content.Milestones.Get(milestoneId);
            if (!_reached.Add(milestoneId))
            {
                return;
            }
            FindCurrentMilestone();
            QueueMilestoneScene(milestoneId, milestone.SceneId);
            if (milestoneId == GameIds.MilestoneChapterEnd)
            {
                var session = RefreshAudience();
                if (session == null)
                {
                    _chapterEndAudience.Add(PlayerId.Local);
                }
                else
                {
                    _chapterEndAudience.UnionWith(session.Players);
                }
            }
            Announce();
            EventBus<MilestoneReachedEvent>.Publish(new MilestoneReachedEvent(milestoneId));
        }

        public void SetFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag))
            {
                throw new ArgumentException("A flag name is needed.", nameof(flag));
            }
            if (IsHost && _flags.Add(flag))
            {
                Announce();
            }
        }

        public void QueueScene(string sceneId)
        {
            if (IsHost && Enqueue(sceneId))
            {
                Announce();
            }
        }

        public void QueueVipScene(string sceneId)
        {
            if (IsHost && sceneId != null && !_hostScenes.HasOffered(sceneId))
            {
                OfferScene(sceneId, isVip: true);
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
            _isMirrored = false;
            _hostSession = _session();
            _worldStoryId = Guid.NewGuid().ToString("N");
            _guestScenes.Clear();
            _hostScenes.Clear();
            _chapterEndAudience.Clear();
            _reached.Clear();
            _flags.Clear();
            _scenes.Clear();
            if (data == null)
            {
                _reached.Add(GameIds.MilestoneAwake);
                Enqueue(_content.Milestones.Get(GameIds.MilestoneAwake).SceneId, hostOnly: false);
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
                        Enqueue(sceneId, hostOnly: true);
                    }
                }
            }
            if (HasReached(GameIds.MilestoneChapterEnd) && !HasFlag(StoryFlags.ChapterEndSeen))
            {
                _chapterEndAudience.Add(_session()?.LocalPlayer ?? PlayerId.Local);
            }
            FindCurrentMilestone();
            Announce();
        }

        public void ResetMirror()
        {
            _reached.Clear();
            _reached.Add(GameIds.MilestoneAwake);
            _flags.Clear();
            _scenes.Clear();
            _hostScenes.Clear();
            _chapterEndAudience.Clear();
            _mirrorScene = null;
            _hasMirrorChapterEnd = false;
            _isMirrored = false;
            FindCurrentMilestone();
            Announce();
        }

        public void WriteSync(BinaryWriter writer, PlayerId player)
        {
            RefreshAudience();
            writer.Write(_worldStoryId);
            Write(writer, _reached);
            Write(writer, _flags);
            Write(writer, _scenes);
            writer.Write(_guestScenes.TryGetValue(player, out var queue) ? queue.Next().Id ?? "" : "");
            writer.Write(_chapterEndAudience.Contains(player));
        }

        public void ReadSync(BinaryReader reader)
        {
            var storyId = reader.ReadString();
            var reached = Read(reader);
            var flags = Read(reader);
            var scenes = Read(reader);
            var scene = reader.ReadString();
            var hasChapterEnd = reader.ReadBoolean();
            scene = scene.Length == 0 ? null : scene;
            var isNews = _isMirrored && _mirrorStoryId == storyId;
            if (_mirrorStoryId != storyId)
            {
                _finishedOnGuest.Clear();
                _hasFinishedMirrorChapterEnd = false;
                _mirrorStoryId = storyId;
            }
            _isMirrored = true;
            if (scene != null && _finishedOnGuest.Contains(scene))
            {
                // The old connection may have dropped before its last request reached the host.
                _requests.Send(new FinishSceneRequest { SceneId = scene });
            }
            if (hasChapterEnd && _hasFinishedMirrorChapterEnd)
            {
                _requests.Send(new FinishChapterRequest());
            }
            if (_reached.SetEquals(reached) && _flags.SetEquals(flags) && _scenes.SequenceEqual(scenes)
                && _mirrorScene == scene && _hasMirrorChapterEnd == hasChapterEnd)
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
            _mirrorScene = scene;
            _hasMirrorChapterEnd = hasChapterEnd;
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
        private bool Enqueue(string sceneId, bool hostOnly = false)
        {
            if (sceneId == null || _hostScenes.HasOffered(sceneId)
                || (sceneId != StoryScenes.BrakeStop && !_content.Dialogue.Any(line => line.SceneId == sceneId)))
            {
                return false;
            }
            _scenes.Add(sceneId);
            if (hostOnly)
            {
                _hostScenes.Add(sceneId, isVip: false);
            }
            else
            {
                OfferScene(sceneId, isVip: false);
            }
            return true;
        }

        private INetSession RefreshAudience()
        {
            var session = _session();
            if (_hostSession != session)
            {
                var wasEligible = _chapterEndAudience.Contains(_hostSession?.LocalPlayer ?? PlayerId.Local);
                _hostSession = session;
                _worldStoryId = Guid.NewGuid().ToString("N");
                _guestScenes.Clear();
                _chapterEndAudience.Clear();
                if (wasEligible)
                {
                    _chapterEndAudience.Add(session?.LocalPlayer ?? PlayerId.Local);
                }
            }
            return session;
        }

        private void OfferScene(string sceneId, bool isVip)
        {
            _hostScenes.Add(sceneId, isVip);
            var session = RefreshAudience();
            if (session == null)
            {
                return;
            }
            foreach (var player in session.Players)
            {
                if (player == session.LocalPlayer)
                {
                    continue;
                }
                if (!_guestScenes.TryGetValue(player, out var queue))
                {
                    _guestScenes[player] = queue = new SceneQueue();
                }
                queue.Add(sceneId, isVip);
            }
        }

        private void RestoreHostVipScene()
        {
            if (Vip?.PendingSceneId is { } sceneId)
            {
                _hostScenes.Add(sceneId, isVip: true);
            }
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
            var session = _session();
            if (!IsHost || _isTrading() || !_canRead(sender) || (session != null && !session.Players.Contains(sender)))
            {
                return;
            }
            RefreshAudience();
            var isLocal = sender == (session?.LocalPlayer ?? PlayerId.Local);
            if (isLocal)
            {
                RestoreHostVipScene();
            }
            var queue = isLocal ? _hostScenes : _guestScenes.GetValueOrDefault(sender);
            var sceneId = request.SceneId;
            var isSolo = INetSession.IsAlone(session) && _guestScenes.Count == 0;
            if (sceneId == null || queue == null || queue.Next(isSolo).Id != sceneId)
            {
                return;
            }

            var vip = Vip;
            var advanced = false;
            if (!queue.Next(isSolo).IsVip)
            {
                advanced = _scenes.Remove(sceneId);
                if (advanced && vip != null)
                {
                    var pendingVip = vip.PendingSceneId;
                    vip.MainSceneFinished(keepPending: !isSolo);
                    if (isSolo && pendingVip != null && vip.PendingSceneId == null)
                    {
                        _hostScenes.Withdraw(pendingVip);
                    }
                }
            }
            else
            {
                if (vip?.PendingSceneId == sceneId)
                {
                    if (!vip.TryFinishScene(sceneId, isCrewRead: !isSolo))
                    {
                        return;
                    }
                    advanced = true;
                }
            }
            queue.Remove(sceneId);
            Announce();
            if (advanced)
            {
                EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
            }
        }

        private void HandleFinishChapter(PlayerId sender, FinishChapterRequest request)
        {
            if (!IsHost || _isTrading() || !_canRead(sender))
            {
                return;
            }
            var session = RefreshAudience();
            if ((session == null || session.Players.Contains(sender))
                && _chapterEndAudience.Remove(sender) && !HasFlag(StoryFlags.ChapterEndSeen))
            {
                SetFlag(StoryFlags.ChapterEndSeen);
                EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
            }
        }
    }
}

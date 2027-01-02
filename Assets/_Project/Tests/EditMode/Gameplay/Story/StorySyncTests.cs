using System.IO;
using System.Linq;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Story;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Story
{
    public class StorySyncTests
    {
        private ChapterRig _host;
        private ChapterRig _guest;
        private PlayerId _guestId;

        [SetUp]
        public void SetUp()
        {
            _host = new ChapterRig();
            _guest = new ChapterRig();
            _guestId = _host.Session.Join(7);
            _guest.Session.IsHost = false;
            _guest.Story.ResetMirror();
        }

        [TearDown]
        public void TearDown()
        {
            _host.Dispose();
            _guest.Dispose();
        }

        [Test]
        public void Guest_SeesTheHostsScenes_AndHearsAMilestoneOnce()
        {
            Assert.That(_guest.Story.PendingSceneId, Is.Null, "nothing of its own before the host speaks");

            _host.ReadScenes();
            _host.Story.QueueScene(StoryScenes.PerfectCatch);
            Send();
            Assert.That(_guest.Story.PendingSceneId, Is.EqualTo(_host.Story.PendingSceneId));
            Assert.That(_guest.Notices, Is.Empty, "no old news on joining");

            _host.Story.Reach(GameIds.MilestoneIngrid);
            Send();
            Send();
            Assert.That(_guest.Story.HasReached(GameIds.MilestoneIngrid), Is.True);
            Assert.That(_guest.Notices.Select(_guest.Texts.Get), Is.EqualTo(new[] { "Ingrid đã tỉnh. Đạt mốc: Người đầu tiên" }));
        }

        [Test]
        public void SceneSkippedByTheGuest_DoesNotComeBack()
        {
            _host.ReadScenes();
            _host.Story.QueueScene(StoryScenes.BrakeStop);
            Send();
            var scene = _guest.Story.PendingSceneId;
            Assert.That(scene, Is.EqualTo(StoryScenes.BrakeStop));

            Finish(_guestId, scene);
            Send();
            Send();

            Assert.That(_guest.Story.PendingSceneId, Is.Null);
            Assert.That(_host.Story.PendingSceneId, Is.EqualTo(scene));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FinishScene_EachReaderKeepsTheirOwnScene_AndOnlyTheFirstCheckpoints(bool guestFirst)
        {
            _host.ReadScenes();
            var milestones = 0;
            var checkpoints = 0;
            EventBus<MilestoneReachedEvent>.Subscribe(e => milestones++);
            EventBus<CheckpointReachedEvent>.Subscribe(e => checkpoints++);
            _host.Story.Reach(GameIds.MilestoneIngrid);
            var scene = _host.Story.PendingSceneId;
            var first = guestFirst ? _guestId : PlayerId.Local;
            var second = guestFirst ? PlayerId.Local : _guestId;

            Finish(first, scene);
            Send();
            Assert.That(guestFirst ? _host.Story.PendingSceneId : _guest.Story.PendingSceneId, Is.EqualTo(scene));
            Assert.That(guestFirst ? _guest.Story.PendingSceneId : _host.Story.PendingSceneId, Is.Null);
            Assert.That(checkpoints, Is.EqualTo(1));

            Finish(second, scene);
            Finish(first, scene);
            _host.Story.Reach(GameIds.MilestoneIngrid);
            Send();
            Assert.That(_host.Story.PendingSceneId, Is.Null);
            Assert.That(_guest.Story.PendingSceneId, Is.Null);
            Assert.That(milestones, Is.EqualTo(1));
            Assert.That(checkpoints, Is.EqualTo(1));
        }

        [Test]
        public void Join_OldScenesAreSkipped_AndReconnectKeepsUnreadScenesOnly()
        {
            _host.Session.Leave(_guestId);
            _host.Story.Reach(GameIds.MilestoneIngrid);
            _host.Session.Join(_guestId.Value);
            Send();
            Assert.That(_guest.Story.HasReached(GameIds.MilestoneIngrid), Is.True);
            Assert.That(_guest.Story.PendingSceneId, Is.Null);

            _host.Story.QueueScene(StoryScenes.PerfectCatch);
            _host.Story.QueueScene(StoryScenes.BrakeStop);
            Finish(_guestId, StoryScenes.PerfectCatch);
            _host.Session.Leave(_guestId);
            _host.Story.QueueScene(StoryScenes.WorkshopDelivery);
            _host.Session.Join(_guestId.Value);
            _guest.Story.ResetMirror();
            Send();
            Assert.That(_guest.Story.PendingSceneId, Is.EqualTo(StoryScenes.BrakeStop));

            Finish(_guestId, StoryScenes.BrakeStop);
            _host.Story.QueueScene(StoryScenes.PerfectCatch);
            Send();
            Assert.That(_guest.Story.PendingSceneId, Is.Null);
        }

        [Test]
        public void Reconnect_FinishRequestLostLocally_DoesNotReplayTheScene()
        {
            _host.Story.QueueScene(StoryScenes.BrakeStop);
            Send();
            Assert.That(_guest.Story.PendingSceneId, Is.EqualTo(StoryScenes.BrakeStop));

            _guest.Story.RememberSceneFinished(StoryScenes.BrakeStop);
            _guest.Story.ResetMirror();
            Send();

            Assert.That(_guest.Story.PendingSceneId, Is.Null);
        }

        [Test]
        public void FinishChapter_FirstReaderSetsSharedFlag_WithoutTakingTheOtherReadersScreen()
        {
            _host.Story.Reach(GameIds.MilestoneChapterEnd);
            _host.ReadScenes();
            Finish(_guestId, GameIds.MilestoneChapterEnd);
            Send();
            Assert.That(_guest.Story.HasPendingChapterEnd, Is.True);

            _host.Requests.Deliver(_guestId, new FinishChapterRequest());
            Send();
            Assert.That(_guest.Story.HasFlag(StoryFlags.ChapterEndSeen), Is.True);
            Assert.That(_guest.Story.HasPendingChapterEnd, Is.False);
            Assert.That(_host.Story.HasPendingChapterEnd, Is.True);
        }

        [Test]
        public void FinishScene_DuringTradingHour_DoesNotConsumeTheScene()
        {
            _host.Story.QueueScene(StoryScenes.BrakeStop);
            _host.Trade.IsOpen = true;
            var previous = _guest.Checkpoints;

            Finish(_guestId, StoryScenes.BrakeStop);
            Send();
            Assert.That(_guest.Story.PendingSceneId, Is.EqualTo(StoryScenes.BrakeStop));
            Assert.That(_guest.Checkpoints, Is.EqualTo(previous));

            _host.Trade.IsOpen = false;
            Finish(_guestId, StoryScenes.BrakeStop);
            Send();
            Assert.That(_guest.Story.PendingSceneId, Is.Null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Reopen_ProfileKeepsOnlyItsOwnUnreadScenesAndChapterEnd(bool guestFirst)
        {
            _host.Session.Leave(_guestId);
            _guestId = _host.Session.Join(7, "guest-profile");
            var first = guestFirst ? _guestId : PlayerId.Local;
            _host.ReadScenes();
            _host.Story.QueueScene(StoryScenes.BrakeStop);
            _host.Story.Reach(GameIds.MilestoneChapterEnd);
            Finish(first, StoryScenes.BrakeStop);
            Finish(first, GameIds.MilestoneChapterEnd);
            _host.Requests.Deliver(first, new FinishChapterRequest());
            _host.Session.Leave(_guestId);

            var save = JsonUtility.ToJson(_host.Story.Capture());
            _host.Dispose();
            _host = new ChapterRig();
            _host.Story.Restore(JsonUtility.FromJson<StorySaveData>(save));

            _guestId = _host.Session.Join(7, "different-profile");
            Send();
            Assert.That(_guest.Story.PendingSceneId, Is.Null);
            Assert.That(_guest.Story.HasPendingChapterEnd, Is.False);

            _guestId = _host.Session.Join(8, "guest-profile");
            Send();
            Assert.That(_host.Story.PendingSceneId, Is.EqualTo(guestFirst ? StoryScenes.BrakeStop : null));
            Assert.That(_guest.Story.PendingSceneId, Is.EqualTo(guestFirst ? null : StoryScenes.BrakeStop));
            Assert.That(_host.Story.HasPendingChapterEnd, Is.EqualTo(guestFirst));
            Assert.That(_guest.Story.HasPendingChapterEnd, Is.EqualTo(!guestFirst));

            var second = guestFirst ? PlayerId.Local : _guestId;
            Finish(second, StoryScenes.BrakeStop);
            Send();
            Assert.That(guestFirst ? _host.Story.PendingSceneId : _guest.Story.PendingSceneId,
                Is.EqualTo(GameIds.MilestoneChapterEnd));
            _host.Story.QueueScene(StoryScenes.BrakeStop);
            Send();
            Assert.That(guestFirst ? _guest.Story.PendingSceneId : _host.Story.PendingSceneId, Is.Null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Reopen_WithoutProfiles_RestoresLegacyHostDialogueAndChapterEnd(bool chapterSeen)
        {
            var flags = chapterSeen ? "[\"chapter-end-seen\"]" : "[]";
            var json = "{\"Milestones\":[\"C1.9\"],\"Flags\":" + flags + ",\"Scenes\":[\"C1.9\"]}";
            _host.Story.Restore(JsonUtility.FromJson<StorySaveData>(json));
            Send();

            Assert.That(_host.Story.PendingSceneId, Is.EqualTo(GameIds.MilestoneChapterEnd));
            Assert.That(_host.Story.HasPendingChapterEnd, Is.EqualTo(!chapterSeen));
            Assert.That(_guest.Story.PendingSceneId, Is.Null);
            Assert.That(_guest.Story.HasPendingChapterEnd, Is.False);
        }

        private void Finish(PlayerId player, string scene) =>
            _host.Requests.Deliver(player, new FinishSceneRequest { SceneId = scene });

        // The bytes CrewRelay carries.
        private void Send()
        {
            var stream = new MemoryStream();
            _host.Story.WriteSync(new BinaryWriter(stream), _guestId);
            stream.Position = 0;
            _guest.Story.ReadSync(new BinaryReader(stream));
        }
    }
}

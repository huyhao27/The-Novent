using System.IO;
using System.Linq;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Story;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Story
{
    public class StorySyncTests
    {
        private ChapterRig _host;
        private ChapterRig _guest;

        [SetUp]
        public void SetUp()
        {
            _host = new ChapterRig();
            _guest = new ChapterRig();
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
            Send();
            var wake = _guest.Story.PendingSceneId;
            Assert.That(wake, Is.Not.Null);

            _host.Requests.Send(new FinishSceneRequest { SceneId = wake });
            Send();
            Send();

            Assert.That(_guest.Story.PendingSceneId, Is.Null);
        }

        // The bytes CrewRelay carries.
        private void Send()
        {
            var stream = new MemoryStream();
            _host.Story.WriteSync(new BinaryWriter(stream));
            stream.Position = 0;
            _guest.Story.ReadSync(new BinaryReader(stream));
        }
    }
}

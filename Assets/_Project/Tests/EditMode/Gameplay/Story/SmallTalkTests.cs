using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Story;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Story
{
    public class SmallTalkTests
    {
        private ChapterRig _rig;
        private SmallTalk _talk;

        [SetUp]
        public void SetUp()
        {
            _rig = new ChapterRig();
            _talk = new SmallTalk(_rig.Story, new StoryFacts(
                _rig.Content, _rig.Storage, _rig.Planner, () => _rig.Station, () => null, () => _rig.Day, () => null, () => null));
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void Ingrid_WorkshopBrokenThenRepaired_ChangesHerTopic()
        {
            Assert.That(_talk.NextLine("ingrid"), Is.EqualTo("NOI_ING_01"));
            Assert.That(_talk.NextLine("ingrid"), Is.EqualTo("NOI_ING_01"), "Nothing else to say yet.");

            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);

            Assert.That(_talk.NextLine("ingrid"), Is.EqualTo("NOI_ING_02"));
        }

        [Test]
        public void Ingrid_TwoLinesFit_DoesNotRepeatTheLastOne()
        {
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            _rig.Story.Reach(GameIds.MilestoneFirstOrder);

            Assert.That(_talk.NextLine("ingrid"), Is.EqualTo("NOI_ING_05"));
            Assert.That(_talk.NextLine("ingrid"), Is.EqualTo("NOI_ING_02"));
            Assert.That(_talk.NextLine("ingrid"), Is.EqualTo("NOI_ING_05"));
        }

        [Test]
        public void Linh_FollowsPortTimeOfDayAndBoss()
        {
            Assert.That(_talk.NextLine("linh"), Is.EqualTo("NOI_LIN_05"));

            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomComms);
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomPort);
            _rig.Day.Set(2, DayPhase.Afternoon);
            Assert.That(_talk.NextLine("linh"), Is.EqualTo("NOI_LIN_06"));

            _rig.Day.Set(2, DayPhase.Evening);
            Assert.That(_talk.NextLine("linh"), Is.EqualTo("NOI_LIN_03"));

            _rig.Story.SetFlag(StoryFlags.BossDefeated);
            Assert.That(_talk.NextLine("linh"), Is.EqualTo("NOI_LIN_04"));
        }

        [Test]
        public void SomebodyElse_SaysNothing()
        {
            Assert.That(_talk.NextLine("tikko"), Is.Null);
            Assert.That(_talk.NextLine(null), Is.Null);
        }
    }
}

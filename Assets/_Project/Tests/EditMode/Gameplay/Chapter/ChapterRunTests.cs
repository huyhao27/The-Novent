using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Shop;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Story;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Chapter
{
    /// <summary>The whole chapter from waking up to Lantern's call, and the ways it must never lock up.</summary>
    public class ChapterRunTests
    {
        private const string ValveEntry = "SHP-01";
        private const string PowerKeyRecipe = "RCP-205";

        private ChapterRig _rig;
        private bool _isReloading;

        [SetUp]
        public void SetUp()
        {
            _isReloading = false;
            _rig = new ChapterRig();
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
        }

        [TestCase(false)]
        [TestCase(true, TestName = "Chapter_ReloadedAfterEveryAction_ReachesTheEnd")]
        public void Chapter_PlayedInOrder_ReachesTheEnd(bool isReloading)
        {
            _isReloading = isReloading;

            Next(GameIds.MilestoneAwake, "Khoang hãm xoay", StationRooms.Airlock);
            Assert.That(_rig.ReadScenes(), Is.EqualTo(new[] { "UI-05" }));

            _rig.Trip(_rig.RepairCost(GameIds.RoomMooring));
            Next(GameIds.MilestoneAwake, "Khoang hãm xoay", GameIds.RoomMooring);
            _rig.Repair(GameIds.RoomMooring);
            Assert.That(_rig.ReadScenes(), Does.Contain(StoryScenes.BrakeStop), "the station stops spinning");
            // The mooring takes the day: the trader calls that evening, on a port still broken.
            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Evening));
            Next(GameIds.MilestoneMoored, "Tikko", GameIds.RoomPort);
            Assert.That(_rig.Expedition.CheckDepart().Reason.Key, Is.EqualTo("expedition.night-locked"));
            _rig.Sell(35, true);
            Assert.That(_rig.ReadScenes(), Is.Empty, "nobody can read the trader before Linh");
            // The first order comes first now, so it stays the latest milestone until the chapter ends.
            _rig.Sleep();
            Assert.That((_rig.Day.Day, _rig.Day.Phase), Is.EqualTo((2, DayPhase.Morning)));

            _rig.Rescue(GameIds.PodIngrid, _rig.RepairCost(GameIds.RoomWorkshop));
            Assert.That(_rig.Story.HasReached(GameIds.MilestoneCinder), Is.True);
            Next(GameIds.MilestoneFirstOrder, "Sửa Xưởng", GameIds.RoomWorkshop);
            _rig.Repair(GameIds.RoomWorkshop);
            Next(GameIds.MilestoneFirstOrder, "Bộ kích nguồn", StationRooms.Airlock);
            Assert.That(_rig.ReadScenes(), Is.EqualTo(new[] { "C1.4", "repair-KH05" }));

            _rig.Skip();
            _rig.Sleep();

            _rig.Trip(Cost(PowerKeyRecipe));
            Next(GameIds.MilestoneFirstOrder, "Bộ kích nguồn", GameIds.RoomWorkshop);
            _rig.Craft(PowerKeyRecipe);
            Next(GameIds.MilestoneFirstOrder, "Linh", StationRooms.Airlock);
            _rig.Rescue(GameIds.PodLinh, _rig.RepairCost(GameIds.RoomComms));
            Next(GameIds.MilestoneFirstOrder, "Khoang liên lạc và Cảng", GameIds.RoomComms);
            _rig.Repair(GameIds.RoomComms);
            Next(GameIds.MilestoneFirstOrder, "Khoang liên lạc và Cảng", GameIds.RoomPort);
            _rig.Sleep();

            _rig.Trip(_rig.RepairCost(GameIds.RoomPort));
            _rig.Repair(GameIds.RoomPort);
            _rig.Skip();
            _rig.Sell(265, true);
            Next(GameIds.MilestoneFirstOrder, "Van tiết lưu", StationRooms.CryoPods);
            Assert.That(_rig.ReadScenes(), Is.EqualTo(new[] { StoryScenes.LinhAfterFirstOrder, "C1.7" }));
            _rig.Sleep();

            _rig.Depart();
            EventBus<BossDefeatedEvent>.Publish(new BossDefeatedEvent(GameIds.Boss, Vector2.zero));
            _rig.Cargo.ItemList.Add(new ItemAmount(GameIds.BossCore, 1));
            _rig.FlyHome();
            Next(GameIds.MilestoneFirstOrder, "Van tiết lưu", StationRooms.Airlock);
            Assert.That(_rig.Story.HasFlag(StoryFlags.BossLootHome), Is.True);

            _rig.Trip(new ItemAmount("RES-101", 24), new ItemAmount("RES-103", 16));
            _rig.Sell(2000, false);
            _rig.Sleep();
            Next(GameIds.MilestoneFirstOrder, "Van tiết lưu", GameIds.RoomComms);
            _rig.Requests.Send(new BuyRequest { EntryId = ValveEntry });
            Assert.That(_rig.Storage.Tally, Is.EqualTo(300));
            _rig.Craft("RCP-101", 8);
            _rig.Craft("RCP-103", 8);
            Next(GameIds.MilestoneFirstOrder, "Sửa Động cơ", GameIds.RoomEngine);
            _rig.Repair(GameIds.RoomEngine);

            Next(GameIds.MilestoneChapterEnd, "Hết chương 1", null);
            Assert.That(_rig.ReadScenes(), Is.EqualTo(new[] { "C1.9" }));
            _rig.Requests.Send(new FinishChapterRequest());
            Assert.That(_rig.Story.HasFlag(StoryFlags.ChapterEndSeen), Is.True);
            Assert.That(_rig.Expedition.CheckDepart().IsOk, Is.True, "the station stays playable");
        }

        [Test]
        public void EveryTripFails_NothingIsLostForGood()
        {
            _rig.Cheat(Novent.Gameplay.Shared.DevTools.DevCheat.ReachMilestone, GameIds.MilestoneFirstOrder);
            _rig.Cheat(Novent.Gameplay.Shared.DevTools.DevCheat.RepairRoom, GameIds.RoomWorkshop);
            for (var i = 0; i < 4; i++)
            {
                _rig.Depart();
                EventBus<PodDeliveredEvent>.Publish(new PodDeliveredEvent(GameIds.PodLinh));
                _rig.Cargo.ItemList.Add(new ItemAmount(GameIds.BossCore, 1));
                _rig.RunOutOfOxygen();

                Assert.That(_rig.Expedition.LastResult.IsAwaitingChoice, Is.False, "only a quest item was carried");
                Assert.That(_rig.Storage.Count(GameIds.BossCore), Is.Zero);
                Assert.That(_rig.Story.HasFlag(StoryFlags.BossLootHome), Is.False, "so the core comes back in Cinder");
                if (_rig.Day.Phase == DayPhase.Sleep)
                {
                    _rig.Sleep();
                }
            }
            Assert.That(_rig.Day.Day, Is.EqualTo(2));
        }

        [Test]
        public void EmptyHanded_EveryPhaseHasSomethingToDo()
        {
            foreach (DayPhase phase in System.Enum.GetValues(typeof(DayPhase)))
            {
                _rig.Day.Set(1, phase);

                Assert.That(
                    _rig.Expedition.CheckDepart().IsOk || _rig.Day.CheckSkip().IsOk || _rig.Day.CheckSleep().IsOk,
                    phase.ToString());
            }
        }

        [Test]
        public void Valve_AfterSpendingEverything_IsStillOnSaleEveryDay()
        {
            _rig.Cheat(Novent.Gameplay.Shared.DevTools.DevCheat.ReachMilestone, GameIds.MilestoneFirstOrder);
            _rig.Cheat(Novent.Gameplay.Shared.DevTools.DevCheat.RepairRoom, GameIds.RoomComms);
            for (var day = 2; day < 6; day++)
            {
                Assert.That(_rig.Shop.Offers[0].ItemId, Is.EqualTo(GameIds.Valve));
                Assert.That(_rig.Shop.Remaining(ValveEntry), Is.EqualTo(1));
                _rig.Day.Set(day, DayPhase.Morning);
            }
        }

        [Test]
        public void ValveAndCore_AreUsedByTheEngineOnly()
        {
            foreach (var recipe in _rig.Content.Recipes.All)
            {
                foreach (var input in recipe.Inputs)
                {
                    if (input.ItemId is GameIds.Valve or GameIds.BossCore)
                    {
                        Assert.That(recipe.Id, Is.EqualTo("RPR-ENG1"));
                    }
                }
            }
        }

        private ItemAmount[] Cost(string recipeId)
        {
            var inputs = _rig.Content.Recipes.Get(recipeId).Inputs;
            var items = new ItemAmount[inputs.Count];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = inputs[i];
            }
            return items;
        }

        // Checks where the chapter stands, then optionally quits and continues from the save.
        private void Next(string milestoneId, string objective, string hintRoomId)
        {
            if (_isReloading)
            {
                _rig = _rig.Reload();
            }
            Assert.That(_rig.Story.CurrentMilestoneId, Is.EqualTo(milestoneId));
            Assert.That(_rig.ObjectiveText, Does.Contain(objective));
            Assert.That(_rig.Story.Hint.RoomId, Is.EqualTo(hintRoomId), _rig.Story.Hint.Text.ToString());
            Assert.That(_rig.Texts.Get(_rig.Story.Hint.Text), Does.Not.Contain("story."));
        }
    }
}

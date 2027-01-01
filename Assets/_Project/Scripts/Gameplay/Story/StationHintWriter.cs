using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Story
{
    /// <summary>
    /// What to do in the station now and which room to walk to: the objective narrowed down by the time
    /// of day and by what storage already allows.
    /// </summary>
    public sealed class StationHintWriter
    {
        private static readonly string[] s_repairOrder =
        {
            GameIds.RoomMooring, GameIds.RoomWorkshop, GameIds.RoomComms, GameIds.RoomPort, GameIds.RoomEngine
        };

        private readonly StoryFacts _facts;

        public StationHintWriter(StoryFacts facts)
        {
            _facts = facts ?? throw new ArgumentNullException(nameof(facts));
        }

        public StationHint Write(IStory story)
        {
            var phase = _facts.Phase;
            if (phase == DayPhase.Sleep)
            {
                return Hint("sleep", StationRooms.CryoPods);
            }
            foreach (var roomId in s_repairOrder)
            {
                if (CanRepair(story, roomId))
                {
                    return new StationHint(new TextRef("story.hint.repair-ready", RoomName(roomId)), roomId);
                }
            }

            var isPortWorking = _facts.IsWorking(GameIds.RoomPort);
            var hasFirstOrder = story.HasReached(GameIds.MilestoneFirstOrder);
            if (phase == DayPhase.Evening)
            {
                if (hasFirstOrder)
                {
                    return Hint("evening", GameIds.RoomPort);
                }
                return _facts.IsWorking(GameIds.RoomMooring)
                    ? Hint("first-order", GameIds.RoomPort)
                    : Hint("sleep", StationRooms.CryoPods);
            }
            if (phase == DayPhase.Afternoon && isPortWorking && !hasFirstOrder)
            {
                return Hint("nap", StationRooms.CryoPods);
            }
            return Outing(story);
        }

        private StationHint Outing(IStory story)
        {
            if (!_facts.IsWorking(GameIds.RoomMooring))
            {
                return Hint("gather-mooring", StationRooms.Airlock);
            }
            if (!story.HasReached(GameIds.MilestoneIngrid))
            {
                return Hint("ingrid", StationRooms.Airlock);
            }
            if (!_facts.IsWorking(GameIds.RoomWorkshop))
            {
                return Hint("gather-workshop", StationRooms.Airlock);
            }
            if (!story.HasReached(GameIds.MilestoneLinh))
            {
                if (_facts.HasPowerKey)
                {
                    return Hint("linh", StationRooms.Airlock);
                }
                return CanMakePowerKey()
                    ? Hint("make-power-key", GameIds.RoomWorkshop)
                    : Hint("gather-power-key", StationRooms.Airlock);
            }
            foreach (var roomId in new[] { GameIds.RoomComms, GameIds.RoomPort })
            {
                if (!_facts.IsWorking(roomId))
                {
                    return new StationHint(new TextRef("story.hint.gather-room", RoomName(roomId)), StationRooms.Airlock);
                }
            }
            if (_facts.IsWorking(GameIds.RoomEngine))
            {
                return new StationHint(new TextRef("story.hint.done"), null);
            }
            if (story.HasReached(GameIds.MilestoneFirstOrder) && _facts.Stored(GameIds.Valve) == 0)
            {
                return _facts.Tally >= ValvePrice()
                    ? Hint("buy-valve", GameIds.RoomComms)
                    : Hint("earn-valve", StationRooms.Airlock);
            }
            return Hint(_facts.Stored(GameIds.BossCore) > 0 ? "gather-engine" : "boss", StationRooms.Airlock);
        }

        /// <summary>Fills in what the first broken room takes, once the story allows repairing it (web 164, khoangCanSua).</summary>
        public void WriteNeeds(IStory story, List<ItemNeed> needs)
        {
            needs.Clear();
            foreach (var roomId in s_repairOrder)
            {
                var room = _facts.Content.Rooms.Get(roomId);
                if (_facts.IsWorking(roomId))
                {
                    continue;
                }
                if (room.RequiredMilestoneId == null || story.HasReached(room.RequiredMilestoneId))
                {
                    foreach (var input in _facts.Content.Recipes.Get(room.RepairRecipeId).Inputs)
                    {
                        var have = _facts.Stored(input.ItemId) + _facts.Carried(input.ItemId);
                        needs.Add(new ItemNeed(input.ItemId, Math.Min(have, input.Quantity), input.Quantity));
                    }
                }
                return;
            }
        }

        private bool CanRepair(IStory story, string roomId)
        {
            var room = _facts.Content.Rooms.Get(roomId);
            return !_facts.IsWorking(roomId)
                && (room.RequiredMilestoneId == null || story.HasReached(room.RequiredMilestoneId))
                && _facts.CanAfford(_facts.Content.Recipes.Get(room.RepairRecipeId).Inputs, false);
        }

        private bool CanMakePowerKey()
        {
            foreach (var recipe in _facts.Content.Recipes.All)
            {
                if (recipe.OutputId == GameIds.PowerKey)
                {
                    return _facts.CanAfford(recipe.Inputs, true);
                }
            }
            return false;
        }

        private int ValvePrice()
        {
            foreach (var entry in _facts.Content.ShopEntries.All)
            {
                if (entry.ItemId == GameIds.Valve)
                {
                    return entry.Price;
                }
            }
            throw new KeyNotFoundException($"ShopEntry.csv does not sell {GameIds.Valve}.");
        }

        private static StationHint Hint(string name, string roomId)
        {
            return new StationHint(new TextRef("story.hint." + name), roomId);
        }

        private static TextRef RoomName(string roomId)
        {
            return new TextRef("room." + roomId);
        }
    }
}

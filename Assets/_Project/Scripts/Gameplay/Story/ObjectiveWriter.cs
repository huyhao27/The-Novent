using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Story
{
    /// <summary>The chapter objective: one line for the next step, the same outside and in the station.</summary>
    public sealed class ObjectiveWriter
    {
        private readonly StoryFacts _facts;

        public ObjectiveWriter(StoryFacts facts)
        {
            _facts = facts ?? throw new ArgumentNullException(nameof(facts));
        }

        public TextRef Write(IStory story)
        {
            if (!_facts.IsWorking(GameIds.RoomMooring))
            {
                return new TextRef("story.objective.mooring");
            }
            // The trader calls the evening the mooring is repaired, before anything else (C1.2).
            if (_facts.Phase == DayPhase.Evening && !story.HasReached(GameIds.MilestoneFirstOrder))
            {
                return new TextRef("story.objective.first-order");
            }
            if (!story.HasReached(GameIds.MilestoneIngrid))
            {
                return new TextRef("story.objective.ingrid");
            }
            if (!_facts.IsWorking(GameIds.RoomWorkshop))
            {
                return new TextRef("story.objective.workshop");
            }
            if (!story.HasReached(GameIds.MilestoneLinh))
            {
                return new TextRef(_facts.HasPowerKey ? "story.objective.linh" : "story.objective.power-key");
            }
            if (!_facts.IsWorking(GameIds.RoomComms) || !_facts.IsWorking(GameIds.RoomPort))
            {
                return new TextRef("story.objective.comms-port");
            }
            if (!story.HasReached(GameIds.MilestoneFirstOrder))
            {
                return new TextRef(_facts.Phase == DayPhase.Evening
                    ? "story.objective.first-order"
                    : "story.objective.wait-evening");
            }
            return _facts.IsWorking(GameIds.RoomEngine)
                ? new TextRef("story.objective.done")
                : Engine();
        }

        // Counts Cargo too, or the line would still send the player after something already on their back.
        private TextRef Engine()
        {
            var room = _facts.Content.Rooms.Get(GameIds.RoomEngine);
            var missing = new List<TextRef>();
            var isCarryingPart = false;
            foreach (var input in _facts.Content.Recipes.Get(room.RepairRecipeId).Inputs)
            {
                var stored = _facts.Stored(input.ItemId);
                var carried = _facts.Carried(input.ItemId);
                isCarryingPart |= stored < input.Quantity && carried > 0;
                if (stored + carried < input.Quantity)
                {
                    missing.Add(Missing(input, stored + carried));
                }
            }
            if (missing.Count > 0)
            {
                return new TextRef(
                    isCarryingPart ? "story.objective.engine-missing-carrying" : "story.objective.engine-missing",
                    Join(missing));
            }
            return new TextRef(isCarryingPart ? "story.objective.engine-carrying" : "story.objective.engine");
        }

        private static TextRef Missing(ItemAmount input, int have)
        {
            return input.ItemId switch
            {
                GameIds.Valve => new TextRef("story.missing.valve"),
                GameIds.BossCore => new TextRef("story.missing.core"),
                _ => new TextRef("story.missing.count", new TextRef("item." + input.ItemId), have, input.Quantity)
            };
        }

        private static TextRef Join(List<TextRef> parts)
        {
            var line = parts[0];
            for (var i = 1; i < parts.Count; i++)
            {
                line = new TextRef("story.list", line, parts[i]);
            }
            return line;
        }
    }
}

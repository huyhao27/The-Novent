using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Story
{
    /// <summary>One line at a time from Ingrid and Linh; the newest topic comes first.</summary>
    public sealed class SmallTalk : ISmallTalk
    {
        private const string Ingrid = "ingrid";
        private const string Linh = "linh";

        private readonly IStory _story;
        private readonly StoryFacts _facts;
        private readonly Dictionary<string, (string LineId, Func<bool> Fits)[]> _lines;
        private readonly Dictionary<string, string> _last = new();

        public SmallTalk(IStory story, StoryFacts facts)
        {
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _facts = facts ?? throw new ArgumentNullException(nameof(facts));
            _lines = new Dictionary<string, (string LineId, Func<bool> Fits)[]>
            {
                [Ingrid] = new (string, Func<bool>)[]
                {
                    ("NOI_ING_04", () => IsBossDefeated && !HasValve),
                    ("NOI_ING_05", () => _story.HasReached(GameIds.MilestoneFirstOrder) && !IsBossDefeated),
                    ("NOI_ING_02", () => _facts.IsWorking(GameIds.RoomWorkshop)),
                    ("NOI_ING_01", () => !_facts.IsWorking(GameIds.RoomWorkshop))
                },
                [Linh] = new (string, Func<bool>)[]
                {
                    ("NOI_LIN_04", () => IsBossDefeated),
                    ("NOI_LIN_03", () => HasPort && _facts.Phase == DayPhase.Evening),
                    ("NOI_LIN_06", () => HasPort && _facts.Phase != DayPhase.Evening),
                    ("NOI_LIN_05", () => !HasPort || !_facts.IsWorking(GameIds.RoomComms))
                }
            };
        }

        private bool IsBossDefeated => _story.HasFlag(StoryFlags.BossDefeated);

        // Built into the engine, the valve has left the storage.
        private bool HasValve => _facts.Stored(GameIds.Valve) > 0 || _facts.IsWorking(GameIds.RoomEngine);

        private bool HasPort => _facts.IsWorking(GameIds.RoomPort);

        public string NextLine(string residentId)
        {
            if (residentId == null || !_lines.TryGetValue(residentId, out var lines))
            {
                return null;
            }
            _last.TryGetValue(residentId, out var last);
            string next = null;
            foreach (var (lineId, fits) in lines)
            {
                if (!fits())
                {
                    continue;
                }
                next ??= lineId;
                if (lineId != last)
                {
                    next = lineId;
                    break;
                }
            }
            _last[residentId] = next;
            return next;
        }
    }
}

using System;
using Novent.Core;
using Novent.Core.Save;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.UI.Menu
{
    /// <summary>Writes a WorldSummaryData into every world that is saved, and reads it back for the main menu.</summary>
    public sealed class WorldSummaries : IDisposable
    {
        private const string SectionKey = "ui-summary";

        private readonly ISaveStore _store;
        private readonly WorldSection<WorldSummaryData> _section;

        public WorldSummaries(ISaveStore store, SaveService save)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _section = new WorldSection<WorldSummaryData>(save, SectionKey, Capture, _ => { });
        }

        /// <summary>Null when the world's file cannot be read.</summary>
        public WorldSummaryData Read(WorldInfo world)
        {
            // Its own service: the shared one points at the open world and must stay there.
            var save = new SaveService(_store);
            try
            {
                if (!save.Load(world.Slot))
                {
                    return null;
                }
            }
            catch (InvalidOperationException)
            {
                return null;
            }
            return save.TryGet(SectionKey, out WorldSummaryData data) ? data : new WorldSummaryData();
        }

        public void Dispose()
        {
            _section.Dispose();
        }

        /// <summary>"C2.3" belongs to chapter 2; before the first milestone it is chapter 1.</summary>
        public static int ChapterOf(string milestoneId)
        {
            var dot = milestoneId?.IndexOf('.') ?? -1;
            return dot > 1 && int.TryParse(milestoneId.Substring(1, dot - 1), out var chapter) ? chapter : 1;
        }

        private static WorldSummaryData Capture()
        {
            var data = new WorldSummaryData();
            if (Services.TryGet(out IDayCycle cycle))
            {
                data.day = cycle.Day;
                data.phase = cycle.Phase;
            }
            if (Services.TryGet(out IStory story))
            {
                data.chapter = ChapterOf(story.CurrentMilestoneId);
            }
            data.isTripRunning = Services.TryGet(out IExpedition expedition) && expedition.Current != null;
            return data;
        }
    }
}

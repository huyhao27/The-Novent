using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Story
{
    /// <summary>The words for a milestone just reached, the same on every machine.</summary>
    internal static class StoryNotices
    {
        public static TextRef Reached(string milestoneId)
        {
            var name = new TextRef("milestone." + milestoneId);
            var woken = milestoneId == GameIds.MilestoneIngrid ? "speaker.ingrid"
                : milestoneId == GameIds.MilestoneLinh ? "speaker.linh" : null;
            return woken == null
                ? new TextRef("story.milestone-reached", name)
                : new TextRef("story.woke-up", new TextRef(woken), name);
        }
    }
}

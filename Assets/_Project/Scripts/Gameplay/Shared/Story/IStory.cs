using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Story
{
    /// <summary>Chapter milestones, story flags, dialogue queue and the current objective. Shared, saved.</summary>
    public interface IStory
    {
        bool HasReached(string milestoneId);

        bool HasFlag(string flag);

        /// <summary>Latest milestone reached.</summary>
        string CurrentMilestoneId { get; }

        /// <summary>What to do next, one line.</summary>
        TextRef Objective { get; }

        /// <summary>Dialogue scene to play next in the station; null = none.</summary>
        string PendingSceneId { get; }
    }
}

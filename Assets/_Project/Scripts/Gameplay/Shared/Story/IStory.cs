using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Story
{
    /// <summary>Shared chapter progress and the local player's dialogue.</summary>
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

        string DialogueSessionId => null;

        bool HasPendingChapterEnd => HasReached(GameIds.MilestoneChapterEnd) && !HasFlag(StoryFlags.ChapterEndSeen);

        void RememberSceneFinished(string sceneId) { }

        void RememberChapterEndFinished() { }
    }
}

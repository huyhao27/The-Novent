namespace Novent.Gameplay.Shared.Story
{
    /// <summary>Host only.</summary>
    public interface IStoryAuthority : IStory
    {
        bool HasMainScenes => PendingSceneId != null;

        bool HasBlockingVipScenes => HasMainScenes;

        /// <summary>Marks a milestone once, queues its scene and publishes MilestoneReachedEvent.</summary>
        void Reach(string milestoneId);

        void SetFlag(string flag);

        void QueueScene(string sceneId);

        void QueueVipScene(string sceneId) { }
    }
}

using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Story;

namespace Novent.Tests.Gameplay.Creatures
{
    internal sealed class FakeStory : IStoryAuthority
    {
        private readonly HashSet<string> _milestones = new();

        public HashSet<string> Flags { get; } = new();

        public string CurrentMilestoneId => null;

        public TextRef Objective => default;

        public string PendingSceneId => null;

        public bool HasReached(string milestoneId) => _milestones.Contains(milestoneId);

        public void Reach(string milestoneId) => _milestones.Add(milestoneId);

        public void SetFlag(string flag) => Flags.Add(flag);

        public void QueueScene(string sceneId) { }

        public bool HasFlag(string flag) => Flags.Contains(flag);
    }
}

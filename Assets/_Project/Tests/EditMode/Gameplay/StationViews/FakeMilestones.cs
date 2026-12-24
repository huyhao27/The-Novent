using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Story;

namespace Novent.Tests.Gameplay.StationViews
{
    internal sealed class FakeMilestones : IStory
    {
        public readonly HashSet<string> Reached = new();

        public string CurrentMilestoneId => null;

        public TextRef Objective => default;

        public string PendingSceneId => null;

        public bool HasReached(string milestoneId) => Reached.Contains(milestoneId);

        public bool HasFlag(string flag) => false;
    }
}

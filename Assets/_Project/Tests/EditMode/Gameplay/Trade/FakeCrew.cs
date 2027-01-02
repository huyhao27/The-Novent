using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;

namespace Novent.Tests.Gameplay.Trade
{
    /// <summary>Story, day and station as the trading hour sees them.</summary>
    internal sealed class FakeCrew : IStoryAuthority, IDayCycleAuthority, IStation
    {
        public readonly HashSet<string> Milestones = new();
        public readonly HashSet<string> Flags = new();
        public bool ArePortRoomsWorking = true;
        public bool IsMoored = true;

        public int Day { get; private set; } = 3;

        public DayPhase Phase { get; private set; } = DayPhase.Evening;

        public string CurrentMilestoneId => null;

        public TextRef Objective => default;

        public string PendingSceneId { get; set; }

        public bool HasReached(string milestoneId) => Milestones.Contains(milestoneId);

        public bool HasFlag(string flag) => Flags.Contains(flag);

        public void Reach(string milestoneId) => Milestones.Add(milestoneId);

        public void SetFlag(string flag) => Flags.Add(flag);

        public void QueueScene(string sceneId)
        {
        }

        public Verdict CheckSkip() => Verdict.Ok;

        public Verdict CheckSleep() => Verdict.Ok;

        public void CompletePhase() => Phase = DayPhase.Sleep;

        public void CompleteSleep() => Set(Day + 1, DayPhase.Morning);

        public void Set(int day, DayPhase phase)
        {
            Day = day;
            Phase = phase;
        }

        public bool IsWorking(string roomId) => roomId == GameIds.RoomMooring ? IsMoored : ArePortRoomsWorking;

        public Verdict CheckRepair(string roomId) => Verdict.Ok;

        public MaterialPlan PlanRepair(string roomId) => null;
    }
}

using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;

namespace Novent.Tests.UI.Fakes
{
    /// <summary>Trip, story, bag and crew as plain values.</summary>
    internal sealed class FakeWorld : IExpedition, IStory, IGear, ICargo, IFlyers
    {
        public readonly HashSet<string> Reached = new();
        public readonly HashSet<string> Flags = new();
        public readonly List<ItemAmount> BagItems = new();
        public readonly List<Specimen> BagSpecimens = new();

        public TripContext Current { get; set; }

        public float Elapsed { get; set; }

        public TripResult LastResult { get; set; }

        public string CurrentMilestoneId => null;

        public TextRef Objective => default;

        public string PendingSceneId { get; set; }

        public ICargo Cargo => this;

        public IToolbelt Belt => null;

        public IReadOnlyList<GroundDrop> Drops => new List<GroundDrop>();

        public int CapacityGrams { get; set; } = 30000;

        public int UsedGrams { get; set; }

        public IReadOnlyList<ItemAmount> Items => BagItems;

        public IReadOnlyList<Specimen> Specimens => BagSpecimens;

        public int Bottles { get; set; }

        public IFlyer Local { get; set; }

        public IReadOnlyList<IFlyer> All => new[] { Local };

        public bool IsLocalHome { get; set; }
        public bool IsHome(PlayerId player) => IsLocalHome;

        public Verdict CheckDepart()
        {
            return Verdict.Ok;
        }

        public void AddParticipant(ITripParticipant participant)
        {
        }

        public void RemoveParticipant(ITripParticipant participant)
        {
        }

        public bool HasReached(string milestoneId)
        {
            return Reached.Contains(milestoneId);
        }

        public bool HasFlag(string flag)
        {
            return Flags.Contains(flag);
        }

        public int FitCount(string itemId, int quantity)
        {
            return quantity;
        }

        public bool TryGet(PlayerId player, out IFlyer flyer)
        {
            flyer = Local;
            return flyer != null;
        }
    }
}

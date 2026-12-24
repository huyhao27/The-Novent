using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;

namespace Novent.Tests.Gameplay.Gear.Fakes
{
    public sealed class FakeFlyers : IFlyers
    {
        public List<IFlyer> List { get; } = new();
        public IFlyer Local { get; set; }
        public IReadOnlyList<IFlyer> All => List;

        public bool TryGet(PlayerId player, out IFlyer flyer)
        {
            flyer = List.Find(candidate => candidate.Owner == player);
            return flyer != null;
        }
    }
}

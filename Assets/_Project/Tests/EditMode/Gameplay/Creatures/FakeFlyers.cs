using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;

namespace Novent.Tests.Gameplay.Creatures
{
    internal sealed class FakeFlyers : IFlyers
    {
        public List<FakeFlyer> List { get; } = new();

        public IFlyer Local => List.Count > 0 ? List[0] : null;

        public IReadOnlyList<IFlyer> All => List;

        public bool TryGet(PlayerId player, out IFlyer flyer)
        {
            flyer = List.Find(f => f.Owner == player);
            return flyer != null;
        }
    }
}

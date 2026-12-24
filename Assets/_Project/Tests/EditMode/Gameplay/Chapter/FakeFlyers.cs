using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;

namespace Novent.Tests.Gameplay.Chapter
{
    public sealed class FakeFlyers : IFlyers
    {
        private readonly List<IFlyer> _all = new();

        public IFlyer Local => _all.Count > 0 ? _all[0] : null;

        public IReadOnlyList<IFlyer> All => _all;

        public FakeFlyer Add(PlayerId owner)
        {
            var flyer = new FakeFlyer(owner) { Position = FakeTripMap.InCorridor };
            _all.Add(flyer);
            return flyer;
        }

        public void Clear() => _all.Clear();

        public bool TryGet(PlayerId player, out IFlyer flyer)
        {
            flyer = _all.Find(other => other.Owner == player);
            return flyer != null;
        }
    }
}

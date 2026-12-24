using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Gear;

namespace Novent.Tests.Gameplay.Chapter
{
    public sealed class FakeGear : IGearAuthority
    {
        private readonly Dictionary<PlayerId, FakeCargo> _cargo = new();

        public ICargo Cargo => CargoOf(PlayerId.Local);
        public IToolbelt Belt => null;
        public IReadOnlyList<GroundDrop> Drops => Array.Empty<GroundDrop>();

        public ICargo CargoOf(PlayerId player) => _cargo.TryGetValue(player, out var cargo) ? cargo : null;

        public FakeCargo Add(PlayerId player)
        {
            return _cargo[player] = new FakeCargo();
        }

        public void Clear() => _cargo.Clear();
    }
}

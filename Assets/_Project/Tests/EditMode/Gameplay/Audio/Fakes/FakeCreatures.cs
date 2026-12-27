using System.Collections.Generic;
using Novent.Gameplay.Shared.Creatures;

namespace Novent.Tests.Gameplay.Audio
{
    internal sealed class FakeCreatures : ICreatures
    {
        public List<ICreature> All { get; } = new();

        public IReadOnlyList<ICreature> Active => All;

        public IBoss Boss { get; set; }

        public bool TryGet(string id, out ICreature creature)
        {
            creature = All.Find(other => other.Id == id);
            return creature != null;
        }
    }
}

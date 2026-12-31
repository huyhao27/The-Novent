using System.Collections.Generic;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Tests.UI.Fakes
{
    internal sealed class FakeWorlds : IWorldLibrary
    {
        private readonly List<WorldInfo> _worlds = new();

        public FakeWorlds(params string[] names)
        {
            foreach (var name in names)
            {
                _worlds.Add(new WorldInfo { Name = name });
            }
        }

        public WorldInfo Current => null;

        public IReadOnlyList<WorldInfo> List()
        {
            return _worlds;
        }

        public bool TryCreate(string name, int? seed, out WorldInfo world)
        {
            world = null;
            return false;
        }

        public bool TryOpen(string name, out WorldInfo world)
        {
            world = null;
            return false;
        }

        public bool SaveCurrent()
        {
            return false;
        }

        public bool IsFromNewerGame(string name)
        {
            return false;
        }

        public bool Delete(string name)
        {
            return false;
        }
    }
}

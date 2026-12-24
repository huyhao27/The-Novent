using System;
using Novent.Gameplay.Shared.Input;

namespace Novent.Tests.Gameplay.Gear.Fakes
{
    public sealed class FakeCommands : IPlayerCommands
    {
        public PlayerCommand Current { get; set; }

        public void SetOverride(Func<PlayerCommand> source)
        {
        }
    }
}

using System;
using Novent.Gameplay.Shared.Input;

namespace Novent.Tests.Gameplay.Trade
{
    internal sealed class FakeCommands : IPlayerCommands
    {
        public PlayerCommand Command;

        public PlayerCommand Current => Command;

        public void SetOverride(Func<PlayerCommand> source)
        {
        }
    }
}

using System;
using System.Collections.Generic;
using Novent.Core.Session;

namespace Novent.Tests.Gameplay.Gear.Fakes
{
    /// <summary>A hosted session with a second player.</summary>
    public sealed class CrewSession : INetSession
    {
        public static readonly PlayerId Mate = new(7);

        public bool IsHost { get; set; } = true;
        public PlayerId LocalPlayer => PlayerId.Local;
        public IReadOnlyList<PlayerId> Players { get; } = new[] { PlayerId.Local, Mate };
        public int WorldSeed => 1;

        public event Action<PlayerId> PlayerJoined
        {
            add { }
            remove { }
        }

        public event Action<PlayerId> PlayerLeft
        {
            add { }
            remove { }
        }
    }
}

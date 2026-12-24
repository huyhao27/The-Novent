using Novent.Gameplay.Shared.Input;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>What a tool gets each step.</summary>
    public readonly struct ToolStep
    {
        public ToolStep(in PlayerCommand command, float deltaTime, bool isSelected, bool canFire, bool isStunned)
        {
            Command = command;
            DeltaTime = deltaTime;
            IsSelected = isSelected;
            CanFire = canFire;
            IsStunned = isStunned;
        }

        public PlayerCommand Command { get; }
        public float DeltaTime { get; }

        /// <summary>In the hand now. Holstered tools still step, to cool down and to let a beam run out.</summary>
        public bool IsSelected { get; }

        /// <summary>False while reeling from any hit: no new shot, but a beam already holding goes on.</summary>
        public bool CanFire { get; }

        /// <summary>Full stun: a beam slips too.</summary>
        public bool IsStunned { get; }
    }
}

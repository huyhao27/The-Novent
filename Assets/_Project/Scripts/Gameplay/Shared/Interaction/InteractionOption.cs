using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.Shared.Interaction
{
    /// <summary>Something the actor could do where they stand, offered by a provider.</summary>
    public readonly struct InteractionOption
    {
        public InteractionOption(
            string kind,
            string targetId,
            Vector2 position,
            int priority,
            float holdSeconds = 0f,
            InteractionButton button = InteractionButton.Interact,
            InteractionInterrupts interrupts = InteractionInterrupts.HeavyHit,
            Verdict? availability = null,
            TextRef label = default)
        {
            Kind = kind;
            TargetId = targetId;
            Position = position;
            Priority = priority;
            HoldSeconds = holdSeconds;
            Button = button;
            Interrupts = interrupts;
            Availability = availability ?? Verdict.Ok;
            Label = label;
        }

        /// <summary>One of InteractionKinds; the prompt text is "prompt.&lt;kind&gt;" unless Label is set.</summary>
        public string Kind { get; }

        public string TargetId { get; }

        public Vector2 Position { get; }

        /// <summary>Higher wins when several options share a button. See InteractionPriority.</summary>
        public int Priority { get; }

        /// <summary>0 = done on press.</summary>
        public float HoldSeconds { get; }

        public InteractionButton Button { get; }

        public InteractionInterrupts Interrupts { get; }

        /// <summary>When not Ok the option is shown with its reason and cannot be used.</summary>
        public Verdict Availability { get; }

        public TextRef Label { get; }
    }
}

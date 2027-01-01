using System;
using UnityEngine;

namespace Novent.UI.Hints
{
    /// <summary>One hint: when it helps, when it is learned, and where to look.</summary>
    public sealed class HintStep
    {
        public HintStep(string id, Func<HintFacts, bool> when)
        {
            Id = id;
            When = when;
        }

        public string Id { get; }

        public Func<HintFacts, bool> When { get; }

        /// <summary>The player did it. Null = reading it is enough.</summary>
        public Func<HintFacts, bool> Learned { get; set; }

        public Func<HintFacts, Vector2?> Target { get; set; }

        /// <summary>The smaller of the two marks round the target.</summary>
        public bool IsSmallTarget { get; set; }

        /// <summary>Text key suffix when it differs from the id.</summary>
        public Func<HintFacts, string> TextId { get; set; }

        /// <summary>Total seconds on screen after which it counts as learned; 0 = until done.</summary>
        public float Seconds { get; set; }

        /// <summary>Hint that has to be learned before this one makes sense.</summary>
        public string After { get; set; }

        /// <summary>No sentence, only the mark at what to look at (web 164, GD-181); any spoken hint goes first.</summary>
        public bool IsSilent { get; set; }

        /// <summary>Danger: drawn in the warning colour.</summary>
        public bool IsUrgent { get; set; }

        /// <summary>Comes back on every trip instead of being learned for good.</summary>
        public bool IsPerTrip { get; set; }
    }
}

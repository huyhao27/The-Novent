namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// The local player went on from a line, to the next one or out of the dialogue. A line that follows
    /// comes as DialogueLineShownEvent after this. Published on this machine only.
    /// </summary>
    public readonly struct DialogueAdvancedEvent
    {
        public DialogueAdvancedEvent(string lineId)
        {
            LineId = lineId;
        }

        /// <summary>The line that was left.</summary>
        public string LineId { get; }
    }
}

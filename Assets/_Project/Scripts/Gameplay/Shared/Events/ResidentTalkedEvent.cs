namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// The local player pressed E at somebody living in the station; the UI shows what they say. Published
    /// on this machine only.
    /// </summary>
    public readonly struct ResidentTalkedEvent
    {
        public ResidentTalkedEvent(string speakerId)
        {
            SpeakerId = speakerId;
        }

        /// <summary>Speaker id of Dialogue.csv.</summary>
        public string SpeakerId { get; }
    }
}

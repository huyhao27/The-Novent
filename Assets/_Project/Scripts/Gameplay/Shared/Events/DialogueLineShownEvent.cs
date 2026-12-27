namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A dialogue line came on this machine's screen, or the dialogue closed.</summary>
    public readonly struct DialogueLineShownEvent
    {
        public DialogueLineShownEvent(string sceneId, string lineId, string speakerId = null)
        {
            SceneId = sceneId;
            LineId = lineId;
            SpeakerId = speakerId;
        }

        /// <summary>Null when the dialogue closed, and for small talk, which belongs to no scene.</summary>
        public string SceneId { get; }

        /// <summary>Row of Dialogue.csv or a line of small talk; null when the dialogue closed.</summary>
        public string LineId { get; }

        /// <summary>Who says it, as in Dialogue.csv.</summary>
        public string SpeakerId { get; }
    }
}

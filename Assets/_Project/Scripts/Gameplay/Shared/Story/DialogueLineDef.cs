namespace Novent.Gameplay.Shared.Story
{
    /// <summary>Dialogue.csv: one line of a scene, in order.</summary>
    public sealed class DialogueLineDef
    {
        public DialogueLineDef(string sceneId, string lineId, string speakerId, string portraitId)
        {
            SceneId = sceneId;
            LineId = lineId;
            SpeakerId = speakerId;
            PortraitId = portraitId;
        }

        public string SceneId { get; }

        /// <summary>Also the text key.</summary>
        public string LineId { get; }

        public string SpeakerId { get; }

        public string PortraitId { get; }
    }
}

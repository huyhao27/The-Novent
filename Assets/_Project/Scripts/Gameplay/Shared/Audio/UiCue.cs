namespace Novent.Gameplay.Shared.Audio
{
    /// <summary>What the UI did, for its sound.</summary>
    public enum UiCue
    {
        Press = 0,
        Confirm = 1,
        Back = 2,
        Hover = 3,
        PanelOpened = 4,
        PanelClosed = 5,
        DialogueAdvanced = 6,
        HintShown = 7,

        /// <summary>A button was pressed that is locked because Tally is short.</summary>
        NotEnoughTally = 8,
        ConfirmBoxOpened = 9,
        TradeReportOpened = 10,
        ChapterEndOpened = 11
    }
}

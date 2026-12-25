namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>A wall between two rooms is painted once from each side. Saved as a number: append only.</summary>
    public enum PaintedShow
    {
        Always,

        /// <summary>Only from inside its own room, or while the other room is not discovered.</summary>
        Own,

        /// <summary>Unless one stands in the other room.</summary>
        Shared
    }
}

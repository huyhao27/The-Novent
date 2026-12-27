namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>
    /// The diagnosis board the local player is looking at. Per machine: opening and closing it is
    /// nobody else's business, only the pick goes to the rules. Get it with Services.Get&lt;ITradeBoard&gt;().
    /// </summary>
    public interface ITradeBoard
    {
        bool IsOpen { get; }

        /// <summary>Whose ship is on the board; -1 while it is closed.</summary>
        int Dock { get; }

        /// <param name="module">1-based.</param>
        void Pick(int module);

        void Close();
    }
}

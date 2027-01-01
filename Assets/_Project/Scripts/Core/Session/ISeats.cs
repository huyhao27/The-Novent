namespace Novent.Core.Session
{
    /// <summary>Who sits where in a co-op room, 1 to the room size. Only tells players apart.</summary>
    public interface ISeats
    {
        /// <summary>0 when unknown, as when playing alone.</summary>
        int SeatOf(PlayerId player);
    }
}

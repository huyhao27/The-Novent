namespace Novent.UI.Menu
{
    /// <summary>Who can come along when a world is started.</summary>
    public enum PlayMode
    {
        Alone = 0,

        /// <summary>Friends join with a code, through the relay.</summary>
        HostOnline = 1,

        /// <summary>Friends join by IP address on the same network.</summary>
        HostLan = 2
    }
}

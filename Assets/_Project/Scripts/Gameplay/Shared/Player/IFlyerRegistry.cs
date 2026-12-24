using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>
    /// Where the network layer plugs in the other players' flyers, driven by synced state. Everything
    /// that reads IFlyers (creatures, towing, views) then sees them. Emptied when the trip ends.
    /// </summary>
    public interface IFlyerRegistry
    {
        /// <summary>Adds a remote flyer, replacing the one its owner had. The local flyer cannot be added.</summary>
        void AddRemote(IFlyer flyer);

        void RemoveRemote(PlayerId owner);
    }
}

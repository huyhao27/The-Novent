namespace Novent.Gameplay.Shared.Map
{
    public interface IMovableMap
    {
        /// <summary>Moves the whole crew to another space of the trip.</summary>
        void MoveTo(string sceneId);

        /// <summary>Client, before a followed trip begins: build the map the host built, not this machine's.</summary>
        void FollowHost(bool isFirstMap);
    }
}

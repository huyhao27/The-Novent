namespace Novent.Gameplay.Shared.Map
{
    public interface IMovableMap
    {
        /// <summary>Moves the whole crew to another space of the trip.</summary>
        void MoveTo(string sceneId);
    }
}

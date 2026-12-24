namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>Put on an override prefab (e.g. to drive an Animator) to hear the state of what it draws.</summary>
    public interface IVisualStateReceiver
    {
        void ShowState(string state);
    }
}

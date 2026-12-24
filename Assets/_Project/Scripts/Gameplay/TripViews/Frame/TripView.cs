using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What every trip view shares: the kit and the current space.</summary>
    public abstract class TripView : ITripView
    {
        protected TripView(TripViewKit kit)
        {
            Kit = kit;
        }

        protected TripViewKit Kit { get; }

        protected MapScene Scene { get; private set; }

        public void Enter(MapScene scene)
        {
            Scene = scene;
            OnEnter();
        }

        public abstract void Refresh(in TripFrame frame);

        public void Leave()
        {
            OnLeave();
            Scene = null;
        }

        public virtual void Dispose()
        {
        }

        protected virtual void OnEnter()
        {
        }

        protected virtual void OnLeave()
        {
        }
    }
}

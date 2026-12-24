using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Oxy caches, full or used up.</summary>
    public sealed class CacheView : TripView
    {
        private const float RingRadius = 0.5f;

        private readonly MarkerSet _caches;

        public CacheView(TripViewKit kit)
            : base(kit)
        {
            _caches = new MarkerSet(kit);
        }

        public override void Refresh(in TripFrame frame)
        {
            var colors = Kit.Settings.Colors;
            _caches.Resize(Scene.Caches.Count);
            for (var i = 0; i < Scene.Caches.Count; i++)
            {
                var cache = Scene.Caches[i];
                var marker = Marker.Of(VisualIds.OxygenCache, cache.IsUsed ? VisualStates.Used : VisualStates.Default, cache.Position);
                if (cache.IsUsed)
                {
                    marker.Tint = colors.Spent;
                }
                else
                {
                    marker.RingColor = colors.Oxygen;
                    marker.RingRadius = RingRadius;
                }
                _caches.Draw(i, marker, frame.Window);
            }
        }

        protected override void OnLeave()
        {
            _caches.Clear();
        }
    }
}

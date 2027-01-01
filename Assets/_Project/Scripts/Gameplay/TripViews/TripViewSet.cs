using System.Collections.Generic;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The views of a trip in drawing order. To change how one concept is drawn, put another ITripView
    /// in its line; new art alone needs a catalog entry, not code.
    /// </summary>
    public static class TripViewSet
    {
        public static void AddTo(List<ITripView> views, TripViewKit kit)
        {
            views.Add(new BackdropView(kit));
            views.Add(new DeepSwimmersView(kit));
            views.Add(new SightView(kit));
            views.Add(new DriftingView(kit));
            views.Add(new DropShadowView(kit));
            views.Add(new BeltShadowView(kit));
            views.Add(new RimStreakView(kit));
            views.Add(new SolidsView(kit));
            views.Add(new NightView(kit));
            views.Add(new BeltPaintingView(kit));
            views.Add(new CinderPaintingView(kit));
            views.Add(new DoorView(kit));
            views.Add(new SceneryView(kit));
            views.Add(new CorridorView(kit));
            views.Add(new RoundDoorView(kit));
            views.Add(new PocketView(kit));
            views.Add(new PortalView(kit));
            views.Add(new NodeView(kit));
            views.Add(new CacheView(kit));
            views.Add(new BeaconView(kit));
            views.Add(new DropView(kit));
            views.Add(new HazardView(kit));
            views.Add(new CreatureView(kit));
            views.Add(new BossView(kit));
            views.Add(new PodView(kit));
            views.Add(new PracticeBuoyView(kit));
            // Tells the kit where the local player's tool tip is, which the tools need.
            views.Add(new PlayerView(kit));
            views.Add(new CoverView(kit));
            views.Add(new CaptureCameraView(kit));
            views.Add(new ToolView(kit));
            views.Add(new AimView(kit));
            views.Add(new NodeBreakView(kit));
            views.Add(new SceneEffectsView(kit));
            views.Add(new CreatureEffectsView(kit));
            views.Add(new BossEffectsView(kit));
            views.Add(new PlayerEffectsView(kit));
            views.Add(new IdlePuffView(kit));
            views.Add(new ToolEffectsView(kit));
            views.Add(new FingerShadowView(kit));
            // Collects the light of everything that glows this frame, and decides which lamps flash.
            views.Add(new LightView(kit));
            views.Add(new FarFlashView(kit));
        }
    }
}

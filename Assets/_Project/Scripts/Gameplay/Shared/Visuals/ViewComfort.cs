using Novent.Core;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>The picture as designed, for scenes and tests that run without the settings screen.</summary>
    public sealed class ViewComfort : IViewComfort
    {
        public static readonly IViewComfort Default = new ViewComfort();

        private ViewComfort()
        {
        }

        public static IViewComfort Current => Services.TryGet<IViewComfort>(out var comfort) ? comfort : Default;

        public bool IsMotionReduced => false;

        public bool IsFlickerReduced => false;

        public float Brightness => 1f;

        public float DustShare => 1f;

        public bool HasLights => true;
    }
}

using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Shared.Cameras
{
    /// <summary>The local cinematic overlay and the trip view's requests to the camera.</summary>
    public interface ICameraFilm
    {
        bool IsPlaying { get; }
        string Title { get; }
        float BarShare { get; }
        float TitleBottomShare { get; }
        float TitleHeightShare { get; }
        BossFallFrame? BossFall { get; }
        float DiscoveryRange { get; }
        float ChaseRange { get; }
        float AirlockRange { get; }
        float PlaceCooldown { get; }

        bool WatchPlace(string id, string title, Vector2 point, Vector2 player, float seconds, bool isPictureReady = false);
        void ShowBossFall(Vector2 point, Vector2 player, MapScene scene);
        void Interrupt(bool easeBack = false);
    }
}

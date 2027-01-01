using UnityEngine;

namespace Novent.Gameplay.Shared.Cameras
{
    /// <summary>A station target whose view can bring two speakers together over an open dialogue.</summary>
    public interface IDialogueCameraTarget : ICameraTarget
    {
        Vector2? Partner { get; }
        Vector2 DialogueCenter(Vector2 partner);
        Vector2 SpeakerOffset(Vector2 focus, Vector2 halfView);
    }
}

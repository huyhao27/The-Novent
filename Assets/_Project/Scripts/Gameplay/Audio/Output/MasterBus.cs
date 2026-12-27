using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// The last step of the mix. Sits on the scene's AudioListener, where Unity hands over the sum of all
    /// sources; SoundDriver puts it there.
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class MasterBus : MonoBehaviour
    {
        private Limiter _limiter;

        private void Awake()
        {
            _limiter = new Limiter(AudioSettings.outputSampleRate);
        }

        // Audio thread.
        private void OnAudioFilterRead(float[] data, int channels)
        {
            _limiter?.Process(data, channels);
        }
    }
}

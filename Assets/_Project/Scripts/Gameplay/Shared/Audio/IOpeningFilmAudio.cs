namespace Novent.Gameplay.Shared.Audio
{
    /// <summary>The local opening film's transport. The film can also play without this service.</summary>
    public interface IOpeningFilmAudio
    {
        bool IsSpeaking { get; }
        void Begin();
        void EnterScene(int scene);
        void Speak(string line);
        void Follow(int scene, double seconds);
        void SkipScene();
        void End();
    }
}

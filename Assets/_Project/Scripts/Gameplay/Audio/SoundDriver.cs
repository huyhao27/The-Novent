using System.Collections.Generic;
using Novent.Core;
using Novent.Gameplay.Shared.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Lives as long as the game: owns the AudioSources, so sounds and music go on while scenes change, and
    /// steps the director. Runs on real time: menus are heard while the game stands still.
    /// </summary>
    public sealed class SoundDriver : MonoBehaviour
    {
        // A frame that took this long was a scene load; fades must not jump over it.
        private const float MaxStep = 0.1f;

        // A camera may be created after its scene was loaded.
        private const float SearchSeconds = 0.5f;

        private readonly SoundWorld _world = new();
        private readonly List<GameObject> _roots = new();
        private SoundDirector _director;
        private MusicOutput _music;
        private MasterBus _bus;
        private OpeningFilmAudio _openingFilm;
        private float _searchAt;

        public void Bind(SoundCatalog catalog, MixSettings mix, MusicSettings music, CueSettings cues)
        {
            var library = new SoundLibrary(catalog);
            _openingFilm = new OpeningFilmAudio(library, transform);
            Services.Register<IOpeningFilmAudio>(_openingFilm);
            var random = new Random();
            var levels = new MixLevels(mix);
            _music = new MusicOutput(library, levels, transform, () => AudioSettings.dspTime, music.OpenCutoff);
            _director = new SoundDirector(
                _world, new SourceOutput(library, transform), _music, levels, mix, music, cues, () => (float)random.NextDouble());
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Services.TryGet<IOpeningFilmAudio>(out var registered) && registered == _openingFilm)
            {
                Services.Unregister<IOpeningFilmAudio>();
            }
            _director?.Dispose();
        }

        private void Update()
        {
            if (_director == null)
            {
                return;
            }
            if (_bus == null && Time.unscaledTime >= _searchAt)
            {
                _searchAt = Time.unscaledTime + SearchSeconds;
                AttachBus();
            }
            var deltaTime = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            _world.Refresh();
            Services.TryGet(out IAudioLevels levels);
            _openingFilm.Step(deltaTime, levels);
            _director.Step(deltaTime, AudioSettings.dspTime, levels, _openingFilm.IsPlaying);
            _music.Step(deltaTime);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _searchAt = 0f;
        }

        // Every scene brings its own listener. Without one there is nothing to hear and nothing to do.
        private void AttachBus()
        {
            for (var i = 0; i < SceneManager.sceneCount && _bus == null; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }
                scene.GetRootGameObjects(_roots);
                for (var j = 0; j < _roots.Count && _bus == null; j++)
                {
                    var listener = _roots[j].GetComponentInChildren<AudioListener>();
                    if (listener != null && !listener.TryGetComponent(out _bus))
                    {
                        _bus = listener.gameObject.AddComponent<MasterBus>();
                    }
                }
            }
            _roots.Clear();
        }
    }
}

using System;
using System.Collections.Generic;
using Novent.Core.Modules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Sound and music. Needs no other module and none needs it: it listens to events and reads what is
    /// there. Without a catalog the game is silent.
    /// </summary>
    [Serializable]
    public sealed class AudioModule : IGameModule
    {
        [Tooltip("Empty = Resources/SoundCatalog.")]
        [SerializeField] private SoundCatalog _catalog;

        [Tooltip("Empty = the designed numbers.")]
        [SerializeField] private SoundConfig _config;

        [NonSerialized] private GameObject _driver;

        public IReadOnlyList<Type> RequiredServices => Array.Empty<Type>();

        public void Install()
        {
            // Edit mode (tests) has no frames and must stay silent.
            if (!Application.isPlaying)
            {
                return;
            }
            var catalog = _catalog != null ? _catalog : Resources.Load<SoundCatalog>(SoundCatalog.ResourcesPath);
            var hasConfig = _config != null;
            _driver = new GameObject("[Audio]");
            Object.DontDestroyOnLoad(_driver);
            _driver.AddComponent<SoundDriver>().Bind(
                catalog,
                hasConfig ? _config.Mix : new MixSettings(),
                hasConfig ? _config.Music : new MusicSettings(),
                hasConfig ? _config.Cues : new CueSettings());
        }

        public void Uninstall()
        {
            if (_driver != null && Application.isPlaying)
            {
                Object.Destroy(_driver);
            }
            _driver = null;
        }
    }
}

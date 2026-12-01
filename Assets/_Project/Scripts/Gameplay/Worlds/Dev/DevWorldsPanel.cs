using System;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Worlds;
using UnityEngine;

namespace Novent.Gameplay.Worlds.Dev
{
    /// <summary>
    /// Test panel for Scenes/Dev/Worlds_Test: create, list, open and save worlds, plus a counter that
    /// stands for one module's saved section (key "dev.counter").
    /// </summary>
    public sealed class DevWorldsPanel : MonoBehaviour
    {
        private const string CounterKey = "dev.counter";

        [Serializable]
        private sealed class CounterSection
        {
            public int value;
        }

        private IWorldLibrary _worlds;
        private SaveService _save;
        private string _name = "Ember";
        private string _seed = "";
        private int _counter;
        private string _message = "";

        private void Awake()
        {
            _worlds = Services.Get<IWorldLibrary>();
            _save = Services.Get<SaveService>();
        }

        private void OnEnable()
        {
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
            EventBus<WorldSavingEvent>.Subscribe(HandleWorldSaving);
        }

        private void OnDisable()
        {
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
            EventBus<WorldSavingEvent>.Unsubscribe(HandleWorldSaving);
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            _counter = _save.TryGet(CounterKey, out CounterSection section) ? section.value : 0;
        }

        private void HandleWorldSaving(WorldSavingEvent e)
        {
            _save.Set(CounterKey, new CounterSection { value = _counter });
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 380, 500), GUI.skin.box);
            var current = _worlds.Current;
            GUILayout.Label(current == null ? "No world open" : $"Open: {current.Name}  seed {current.Seed}  slot {current.Slot}");
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Counter (module data): {_counter}");
            if (GUILayout.Button("+1", GUILayout.Width(40)))
            {
                _counter++;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            _name = GUILayout.TextField(_name, GUILayout.Width(150));
            _seed = GUILayout.TextField(_seed, GUILayout.Width(80));
            if (GUILayout.Button("Create"))
            {
                int? seed = int.TryParse(_seed, out var parsed) ? parsed : null;
                _message = _worlds.TryCreate(_name, seed, out var world) ? $"Created {world.Name}" : "Create refused";
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Save"))
            {
                _message = _worlds.SaveCurrent() ? "Saved" : "Save refused";
            }

            GUILayout.Label("Saved worlds:");
            foreach (var world in _worlds.List())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{world.Name} (seed {world.Seed})");
                if (GUILayout.Button("Open", GUILayout.Width(60)))
                {
                    _message = _worlds.TryOpen(world.Name, out _) ? $"Opened {world.Name}" : "Open failed";
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.Label(_message);
            GUILayout.EndArea();
        }
    }
}

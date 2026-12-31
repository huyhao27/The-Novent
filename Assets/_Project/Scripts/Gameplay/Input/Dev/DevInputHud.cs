using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using UnityEngine;

namespace Novent.Gameplay.Input.Dev
{
    /// <summary>
    /// Test-scene readout of the live input context: what is receiving input, Move, held buttons and
    /// recent context changes. Esc stands in for a panel: Pause opens one, Cancel closes it. Reads input
    /// only through IGameInput, the way any other module would. IMGUI on purpose: dev only.
    /// </summary>
    public sealed class DevInputHud : MonoBehaviour
    {
        private const int LogSize = 6;

        private readonly Queue<string> _log = new();
        private IGameInput _input;
        private GUIStyle _style;

        private void Start()
        {
            _input = Services.Get<IGameInput>();
        }

        private void OnEnable()
        {
            EventBus<InputContextChangedEvent>.Subscribe(HandleContextChanged);
        }

        private void OnDisable()
        {
            EventBus<InputContextChangedEvent>.Unsubscribe(HandleContextChanged);
        }

        private void Update()
        {
            if (_input == null)
            {
                return;
            }
            if (_input.WasPressed(InputCommand.Pause))
            {
                _input.PushUI();
            }
            else if (_input.WasPressed(InputCommand.Cancel))
            {
                _input.PopUI();
            }
        }

        private void HandleContextChanged(InputContextChangedEvent evt)
        {
            _log.Enqueue($"{Time.frameCount}: {evt.Previous} -> {evt.Current}");
            while (_log.Count > LogSize)
            {
                _log.Dequeue();
            }
        }

        private void OnGUI()
        {
            if (_input == null)
            {
                return;
            }
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 18 };

            GUILayout.BeginArea(new Rect(16, 16, 520, 600), GUI.skin.box);
            GUILayout.Label($"Context: <b>{_input.Context}</b>", new GUIStyle(_style) { richText = true });
            GUILayout.Label($"Move: {_input.Move}", _style);
            GUILayout.Label($"Held: {HeldCommands()}", _style);
            GUILayout.Label("Esc: open panel (Pause) / close panel (Cancel)", _style);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Open panel"))
            {
                _input.PushUI();
            }
            if (GUILayout.Button("Close panel"))
            {
                _input.PopUI();
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("Base context:", _style);
            GUILayout.BeginHorizontal();
            foreach (var context in new[] { InputContext.Flight, InputContext.Walk, InputContext.UI })
            {
                if (GUILayout.Button(context.ToString()))
                {
                    _input.SetBaseContext(context);
                }
            }
            GUILayout.EndHorizontal();

            foreach (var line in _log)
            {
                GUILayout.Label(line, _style);
            }
            GUILayout.EndArea();
        }

        private string HeldCommands()
        {
            var held = new List<string>();
            foreach (InputCommand command in System.Enum.GetValues(typeof(InputCommand)))
            {
                if (_input.IsHeld(command))
                {
                    held.Add(command.ToString());
                }
            }
            return held.Count > 0 ? string.Join(", ", held) : "-";
        }
    }
}

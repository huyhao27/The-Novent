using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Story;

namespace Novent.UI.Story
{
    /// <summary>The lines of one scene and where the reader is.</summary>
    public sealed class DialogueScript
    {
        private const float WakeLineGap = 0.25f;
        public const float WakeExitDelay = 0.8f;

        private readonly List<DialogueLineDef> _lines = new();
        private int _index;

        public DialogueScript(IContentDatabase content, string sceneId)
        {
            SceneId = sceneId;
            foreach (var line in content.Dialogue)
            {
                if (line.SceneId == sceneId)
                {
                    _lines.Add(line);
                }
            }
        }

        /// <summary>A single line that belongs to no scene; its speaker's id is also the calm portrait.</summary>
        public DialogueScript(string speakerId, string lineId)
        {
            _lines.Add(new DialogueLineDef(null, lineId, speakerId, speakerId));
        }

        /// <summary>Null for small talk, which the story does not wait for.</summary>
        public string SceneId { get; }

        internal const string WakeUpSceneId = "UI-05";

        public bool IsWakeUp => SceneId == WakeUpSceneId;

        public float PauseBeforeLine => Current?.LineId == "VO_BRA_06" ? 2f : 0f;

        public float WakeLineSeconds(int characterCount, bool hasVoice)
        {
            var (recorded, silence) = Current?.LineId switch
            {
                "VO_EMB_08" => (2f, 0f),
                "VO_EMB_09" => (2.4f, 0f),
                "VO_EMB_10" => (3.3f, 2f),
                "VO_EMB_15" => (1.2f, 0f),
                "VO_EMB_16" => (4f, 0f),
                _ => (0f, 0f)
            };
            return (hasVoice && recorded > 0f ? recorded : Math.Max(recorded, 1.2f + characterCount / 18f + silence))
                + WakeLineGap;
        }

        /// <summary>Null once every line was read, or when the scene has none.</summary>
        public DialogueLineDef Current => _index < _lines.Count ? _lines[_index] : null;

        public bool IsLast => _index == _lines.Count - 1;

        /// <summary>False when there was nothing left to show.</summary>
        public bool Advance()
        {
            _index++;
            return Current != null;
        }
    }
}

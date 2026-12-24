using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Story;

namespace Novent.UI.Story
{
    /// <summary>The lines of one scene and where the reader is.</summary>
    public sealed class DialogueScript
    {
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

        public string SceneId { get; }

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

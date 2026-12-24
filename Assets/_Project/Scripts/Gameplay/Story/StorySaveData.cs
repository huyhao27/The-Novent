using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Story
{
    [Serializable]
    public sealed class StorySaveData
    {
        public const string Key = "story";

        public List<string> Milestones = new();
        public List<string> Flags = new();

        /// <summary>Dialogue scenes not read yet, next one first.</summary>
        public List<string> Scenes = new();
    }
}

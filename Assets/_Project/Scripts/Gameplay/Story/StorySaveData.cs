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

        public List<PlayerScenes> Profiles;

        [Serializable]
        public sealed class PlayerScenes
        {
            public string Profile;
            public List<PendingScene> Pending = new();
            public List<string> Seen = new();
            public ChapterReadState ChapterEnd;
        }

        [Serializable]
        public struct PendingScene
        {
            public string Id;
            public bool IsVip;
        }

        public enum ChapterReadState
        {
            Unoffered = 0,
            Pending = 1,
            Seen = 2
        }
    }
}

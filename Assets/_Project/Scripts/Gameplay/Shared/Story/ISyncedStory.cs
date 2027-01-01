using System.IO;

namespace Novent.Gameplay.Shared.Story
{
    /// <summary>The host's story, told to the guests: milestones, flags and waiting scenes.</summary>
    public interface ISyncedStory
    {
        /// <summary>Guest side, on joining: forgets this machine's own story until the host's arrives.</summary>
        void ResetMirror();

        void WriteSync(BinaryWriter writer);

        void ReadSync(BinaryReader reader);
    }
}

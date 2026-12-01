namespace Novent.Core.Save
{
    /// <summary>Where save text lives. FileSaveStore in the game, MemorySaveStore in tests.</summary>
    public interface ISaveStore
    {
        bool TryRead(string slot, out string json);

        /// <summary>The text the slot held before the last Write, kept to recover from a damaged file.</summary>
        bool TryReadBackup(string slot, out string json);

        /// <summary>Replaces the slot; the previous text becomes the backup.</summary>
        void Write(string slot, string json);

        /// <summary>Removes the slot and its backup.</summary>
        void Delete(string slot);
    }
}

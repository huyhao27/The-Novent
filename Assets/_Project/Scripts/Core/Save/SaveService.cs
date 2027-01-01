using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Core.Save
{
    /// <summary>
    /// One save slot made of keyed sections; each feature owns a [Serializable] section class.
    /// In co-op the host owns the world slot and every player keeps a profile slot.
    /// </summary>
    public sealed class SaveService
    {
        /// <summary>Bump when a saved shape changes, and add the step to Migrate.</summary>
        public const int CurrentVersion = 6;

        private readonly ISaveStore _store;
        private readonly Dictionary<string, string> _sections = new();

        public SaveService(ISaveStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public string Slot { get; private set; }

        /// <summary>
        /// Opens a slot. Returns false when nothing was saved there yet (sections start empty).
        /// A damaged file falls back to the backup of the previous save (GDD: keep the previous save).
        /// Throws when both are unreadable, or the save is too new, and leaves the previously open slot
        /// untouched, so a later Save() cannot overwrite the damaged file with an empty one.
        /// </summary>
        public bool Load(string slot)
        {
            // A file cut down to nothing is damage too, as long as there is a previous save.
            if (!_store.TryRead(slot, out var json) || (string.IsNullOrEmpty(json) && !_store.TryReadBackup(slot, out _)))
            {
                Open(slot, null);
                return false;
            }
            if (!TryParse(json, out var file))
            {
                if (!_store.TryReadBackup(slot, out var backup) || !TryParse(backup, out file))
                {
                    throw new InvalidOperationException(
                        $"Save '{slot}' and its backup are not valid saves; the files were left as they are.");
                }
                Debug.LogWarning($"Save '{slot}' was damaged; loaded the previous save instead.");
            }
            if (file.version > CurrentVersion)
            {
                throw new InvalidOperationException(
                    $"Save '{slot}' has version {file.version}; this build reads 1 to {CurrentVersion}.");
            }
            Migrate(file);
            Open(slot, file);
            return true;
        }

        /// <summary>True when the save that Load would read was written by a newer build.</summary>
        public bool IsFromNewerGame(string slot)
        {
            if (!_store.TryRead(slot, out var json))
            {
                return false;
            }
            if (!TryParse(json, out var file) && (!_store.TryReadBackup(slot, out var backup) || !TryParse(backup, out file)))
            {
                return false;
            }
            return file.version > CurrentVersion;
        }

        /// <summary>
        /// Opens a slot with no sections, ignoring what is on disk. For settings-like slots whose files
        /// are beyond repair: losing them is better than not starting the game.
        /// </summary>
        public void OpenEmpty(string slot)
        {
            Open(slot, null);
        }

        public void Save()
        {
            if (Slot == null)
            {
                throw new InvalidOperationException("Call Load(slot) before Save().");
            }
            // Also covers a slot opened empty because its file could not be read.
            if (IsFromNewerGame(Slot))
            {
                Debug.LogWarning($"Save '{Slot}' was written by a newer build; it is left as it is.");
                return;
            }
            var file = new SaveFile { version = CurrentVersion };
            foreach (var pair in _sections)
            {
                file.entries.Add(new SaveEntry { key = pair.Key, json = pair.Value });
            }
            _store.Write(Slot, JsonUtility.ToJson(file));
        }

        /// <summary>
        /// Stores a section. T is a [Serializable] class with public (or [SerializeField]) fields —
        /// JsonUtility skips properties and writes "{}" for a bare list or dictionary.
        /// </summary>
        public void Set<T>(string key, T section) where T : class
        {
            if (section == null)
            {
                throw new ArgumentNullException(nameof(section));
            }
            _sections[key] = JsonUtility.ToJson(section);
        }

        public bool TryGet<T>(string key, out T section) where T : class
        {
            if (_sections.TryGetValue(key, out var json))
            {
                section = JsonUtility.FromJson<T>(json);
                return true;
            }
            section = default;
            return false;
        }

        public bool Has(string key)
        {
            return _sections.ContainsKey(key);
        }

        public void Remove(string key)
        {
            _sections.Remove(key);
        }

        private static bool TryParse(string json, out SaveFile file)
        {
            try
            {
                file = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<SaveFile>(json);
            }
            catch (ArgumentException)
            {
                file = null;
            }
            return file != null && file.version >= 1;
        }

        private void Open(string slot, SaveFile file)
        {
            Slot = slot;
            _sections.Clear();
            if (file == null)
            {
                return;
            }
            foreach (var entry in file.entries)
            {
                _sections[entry.key] = entry.json;
            }
        }

        private static void Migrate(SaveFile file)
        {
            if (file.version == 1)
            {
                // The new fields are optional. Missing tank amounts load at full capacity.
                file.version = 2;
            }
            if (file.version == 2)
            {
                // Trade starts with both VIP guests unmet; UI settings read the character from their legacy boolean on load.
                file.version = 3;
            }
            if (file.version == 3)
            {
                // Legacy levels and loadout are read as the host's kit by EquipmentService.
                file.version = 4;
            }
            if (file.version == 4)
            {
                // Older expedition sections have no per-member rescue checkpoint.
                file.version = 5;
            }
            if (file.version == 5)
            {
                // The old LastResult remains readable when there are no individual reports.
                file.version = 6;
            }
        }

        [Serializable]
        private sealed class SaveFile
        {
            public int version;
            public List<SaveEntry> entries = new();
        }

        [Serializable]
        private sealed class SaveEntry
        {
            public string key;
            public string json;
        }
    }
}

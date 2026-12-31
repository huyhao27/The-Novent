using System;
using System.Collections.Generic;
using System.Text;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Worlds;
using UnityEngine;

namespace Novent.Gameplay.Worlds
{
    /// <summary>
    /// Host-only world storage: an index slot lists the worlds, each world is one SaveService slot
    /// whose sections belong to the modules. Reads INetSession on every call because the launcher
    /// swaps it when a session starts.
    /// </summary>
    public sealed class WorldLibrary : IWorldLibrary
    {
        public const string IndexSlot = "worlds-index";
        public const string MetaKey = "world.meta";
        private const string SlotPrefix = "world-";
        private const int MaxNameLength = 32;

        private readonly ISaveStore _store;
        private readonly SaveService _save;
        private readonly Func<INetSession> _session;
        private readonly System.Random _seedSource = new();

        public WorldLibrary(ISaveStore store, SaveService save, Func<INetSession> session)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        public WorldInfo Current { get; private set; }

        public IReadOnlyList<WorldInfo> List()
        {
            var worlds = new List<WorldInfo>(ReadIndex().worlds);
            worlds.Sort((a, b) => b.LastSavedUtcTicks.CompareTo(a.LastSavedUtcTicks));
            return worlds;
        }

        public bool TryCreate(string name, int? seed, out WorldInfo world)
        {
            world = null;
            if (!IsHost(nameof(TryCreate)))
            {
                return false;
            }
            var trimmed = name?.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxNameLength || Find(trimmed) != null)
            {
                return false;
            }

            world = new WorldInfo
            {
                Name = trimmed,
                Slot = UniqueSlot(trimmed),
                // Seed choice is the host's alone and is saved, so System.Random here does not break sync.
                Seed = seed ?? _seedSource.Next(),
                LastSavedUtcTicks = DateTime.UtcNow.Ticks
            };
            _save.Load(world.Slot);
            _save.Set(MetaKey, world);
            Current = world;
            EventBus<WorldOpenedEvent>.Publish(new WorldOpenedEvent(world, true));
            SaveCurrent();
            return true;
        }

        public bool TryOpen(string name, out WorldInfo world)
        {
            world = null;
            if (!IsHost(nameof(TryOpen)))
            {
                return false;
            }
            var entry = Find(name?.Trim());
            if (entry == null)
            {
                return false;
            }
            try
            {
                if (!_save.Load(entry.Slot) || !_save.TryGet(MetaKey, out world))
                {
                    Debug.LogWarning($"World '{entry.Name}' has no data in slot {entry.Slot}.");
                    // SaveService now points at the empty slot; keeping the old world current would
                    // write its state there on the next save.
                    Current = null;
                    world = null;
                    return false;
                }
            }
            catch (InvalidOperationException exception)
            {
                // Load leaves the previously open slot untouched when the file is unreadable.
                Debug.LogException(exception);
                return false;
            }
            Current = world;
            EventBus<WorldOpenedEvent>.Publish(new WorldOpenedEvent(world, false));
            return true;
        }

        public bool SaveCurrent()
        {
            if (Current == null || !IsHost(nameof(SaveCurrent)))
            {
                return false;
            }
            if (_save.Slot != Current.Slot)
            {
                Debug.LogError($"World '{Current.Name}' is not the open save slot ({_save.Slot}); not saved.");
                return false;
            }
            // Modules write their sections synchronously in their handlers, before the file is written.
            EventBus<WorldSavingEvent>.Publish(new WorldSavingEvent(Current));
            Current.LastSavedUtcTicks = DateTime.UtcNow.Ticks;
            _save.Set(MetaKey, Current);
            _save.Save();

            var index = ReadIndex();
            index.worlds.RemoveAll(w => w.Slot == Current.Slot);
            index.worlds.Add(Current);
            WriteIndex(index);
            return true;
        }

        public bool IsFromNewerGame(string name)
        {
            var entry = Find(name?.Trim());
            return entry != null && _save.IsFromNewerGame(entry.Slot);
        }

        public bool Delete(string name)
        {
            if (!IsHost(nameof(Delete)))
            {
                return false;
            }
            var index = ReadIndex();
            var trimmed = name?.Trim();
            var entry = index.worlds.Find(w => w.Name == trimmed);
            if (entry == null)
            {
                return false;
            }
            _store.Delete(entry.Slot);
            index.worlds.Remove(entry);
            WriteIndex(index);
            if (Current != null && Current.Slot == entry.Slot)
            {
                Current = null;
            }
            return true;
        }

        private bool IsHost(string operation)
        {
            if (_session().IsHost)
            {
                return true;
            }
            Debug.LogWarning($"World {operation} refused: only the host reads and writes world files.");
            return false;
        }

        private WorldInfo Find(string name)
        {
            return name == null ? null : ReadIndex().worlds.Find(w => w.Name == name);
        }

        private string UniqueSlot(string name)
        {
            var slug = new StringBuilder();
            foreach (var c in name.ToLowerInvariant())
            {
                slug.Append(c is >= 'a' and <= 'z' or >= '0' and <= '9' ? c : '_');
            }
            var index = ReadIndex();
            var slot = SlotPrefix + slug;
            // Names that differ only in accents or symbols ("Trạm 1", "Trạm-1") share a slug; a file
            // left by a lost index must not hand its old sections to the new world.
            for (var i = 2; index.worlds.Exists(w => w.Slot == slot) || _store.TryRead(slot, out _); i++)
            {
                slot = $"{SlotPrefix}{slug}_{i}";
            }
            return slot;
        }

        private WorldIndex ReadIndex()
        {
            if (_store.TryRead(IndexSlot, out var json) && !string.IsNullOrEmpty(json))
            {
                try
                {
                    return JsonUtility.FromJson<WorldIndex>(json) ?? new WorldIndex();
                }
                catch (ArgumentException exception)
                {
                    // The index is rebuilt as worlds get saved again; the world files themselves are untouched.
                    Debug.LogException(exception);
                }
            }
            return new WorldIndex();
        }

        private void WriteIndex(WorldIndex index)
        {
            _store.Write(IndexSlot, JsonUtility.ToJson(index));
        }

        [Serializable]
        private sealed class WorldIndex
        {
            public List<WorldInfo> worlds = new();
        }
    }
}

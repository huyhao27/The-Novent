using System;
using UnityEngine;

namespace Novent.Core.Save
{
    /// <summary>
    /// Saves that belong to this machine, not to a world, each always open: the player's profile
    /// (key bindings, appearance) and the machine's settings (volume, resolution). Opening or
    /// switching worlds never touches them. Write with Profile.Set(key, data) then Profile.Save().
    /// </summary>
    public sealed class LocalSaves
    {
        public const string ProfileSlot = "profile";
        public const string SettingsSlot = "settings";

        public LocalSaves(ISaveStore store)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }
            Profile = Open(store, ProfileSlot);
            Settings = Open(store, SettingsSlot);
        }

        public SaveService Profile { get; }

        public SaveService Settings { get; }

        private static SaveService Open(ISaveStore store, string slot)
        {
            var save = new SaveService(store);
            try
            {
                save.Load(slot);
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogWarning($"{exception.Message} Starting with default {slot}.");
                save.OpenEmpty(slot);
            }
            return save;
        }
    }
}

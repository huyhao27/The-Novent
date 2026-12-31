using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Worlds
{
    /// <summary>
    /// Worlds saved on this machine. Only the host creates, opens and saves (clients never write
    /// files); the calls return false on a client. Each module saves its own part by listening to
    /// WorldSavingEvent / WorldOpenedEvent and using SaveService with its own key.
    /// Order: create or open the world first, then host with new HostOptions(world.Seed) — the
    /// session keeps that seed until it ends. Get it with Services.Get&lt;IWorldLibrary&gt;().
    /// </summary>
    public interface IWorldLibrary
    {
        /// <summary>The open world, or null before Create/TryOpen.</summary>
        WorldInfo Current { get; }

        /// <summary>Saved worlds, most recently saved first.</summary>
        IReadOnlyList<WorldInfo> List();

        /// <summary>
        /// Creates and opens a new world. A null seed picks one. False when the name is empty,
        /// already used, or this machine is not the host.
        /// </summary>
        bool TryCreate(string name, int? seed, out WorldInfo world);

        /// <summary>Opens a saved world by name; false when unknown, unreadable, or not the host.</summary>
        bool TryOpen(string name, out WorldInfo world);

        /// <summary>Asks every module to write its part, then writes the open world. False when nothing is open or not the host.</summary>
        bool SaveCurrent();

        /// <summary>The world was saved by a newer build: this one can neither open nor change it.</summary>
        bool IsFromNewerGame(string name);

        bool Delete(string name);
    }
}

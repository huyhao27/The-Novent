using System;
using Novent.Core.Events;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Events;

namespace Novent.Gameplay.Shared.Worlds
{
    /// <summary>
    /// Ties one module's saved class to the open world: written when the world is saved, handed back
    /// when a world opens. Modules restore in the order they were installed. Dispose to disconnect.
    /// </summary>
    public sealed class WorldSection<T> : IDisposable where T : class
    {
        private readonly SaveService _save;
        private readonly string _key;
        private readonly Func<T> _capture;
        private readonly Action<T> _restore;

        /// <param name="key">Stable key of the section inside the world save.</param>
        /// <param name="restore">Gets null for a new world and for a save made before this section existed.</param>
        public WorldSection(SaveService save, string key, Func<T> capture, Action<T> restore)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _key = key ?? throw new ArgumentNullException(nameof(key));
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
            _restore = restore ?? throw new ArgumentNullException(nameof(restore));
            EventBus<WorldSavingEvent>.Subscribe(HandleSaving);
            EventBus<WorldOpenedEvent>.Subscribe(HandleOpened);
        }

        public void Dispose()
        {
            EventBus<WorldSavingEvent>.Unsubscribe(HandleSaving);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleOpened);
        }

        private void HandleSaving(WorldSavingEvent e)
        {
            _save.Set(_key, _capture());
        }

        private void HandleOpened(WorldOpenedEvent e)
        {
            _restore(_save.TryGet(_key, out T data) ? data : null);
        }
    }
}

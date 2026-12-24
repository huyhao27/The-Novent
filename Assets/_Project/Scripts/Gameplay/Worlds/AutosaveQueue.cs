using System;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Worlds
{
    /// <summary>
    /// Saves the open world after checkpoints. One action often reaches several (a repair and the
    /// milestone it brings), so they are collected and written once when flushed.
    /// </summary>
    public sealed class AutosaveQueue : IDisposable
    {
        private readonly IWorldLibrary _worlds;
        private readonly Func<INetSession> _session;
        private bool _isPending;

        public AutosaveQueue(IWorldLibrary worlds, Func<INetSession> session)
        {
            _worlds = worlds ?? throw new ArgumentNullException(nameof(worlds));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            EventBus<CheckpointReachedEvent>.Subscribe(HandleCheckpoint);
        }

        public void Flush()
        {
            if (!_isPending)
            {
                return;
            }
            _isPending = false;
            // No world is open in dev scenes, and a guest's world is the host's to write.
            if (_worlds.Current != null && _session().IsHost)
            {
                _worlds.SaveCurrent();
            }
        }

        public void Dispose()
        {
            EventBus<CheckpointReachedEvent>.Unsubscribe(HandleCheckpoint);
        }

        private void HandleCheckpoint(CheckpointReachedEvent e)
        {
            _isPending = true;
        }
    }
}

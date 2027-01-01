using System;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.UI.Menu
{
    /// <summary>
    /// From "this world" to standing in the station: open the world, start its session, change scene
    /// once the session runs. Guests only join; the host's scene change brings them along.
    /// </summary>
    public sealed class WorldStarter : IDisposable
    {
        private readonly IWorldLibrary _worlds;
        private readonly ISessionLauncher _launcher;
        private readonly ISceneFlow _flow;
        private bool _isStarting;
        private bool _isNewWorld;
        private bool _hasOpeningFilm;

        public WorldStarter(IWorldLibrary worlds, ISessionLauncher launcher, ISceneFlow flow)
        {
            _worlds = worlds ?? throw new ArgumentNullException(nameof(worlds));
            _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _launcher.StatusChanged += HandleStatus;
        }

        /// <summary>The session could not start; the error is in ISessionLauncher.Status.</summary>
        public event Action<SessionError> Failed;

        public bool TryCreate(string name, PlayMode mode, Action onCreated = null)
        {
            if (!_worlds.TryCreate(name?.Trim(), null, out var world))
            {
                return false;
            }
            onCreated?.Invoke();
            return Start(world, mode, isNewWorld: true);
        }

        public bool TryContinue(string name, PlayMode mode)
        {
            return _worlds.TryOpen(name, out var world) && Start(world, mode, isNewWorld: false);
        }

        /// <summary>Consumes this machine's new-world handoff on its initial arrival in the station.</summary>
        public bool TakeOpeningFilm()
        {
            var hasFilm = _hasOpeningFilm;
            _hasOpeningFilm = false;
            return hasFilm;
        }

        public void JoinCode(string code)
        {
            _isNewWorld = _hasOpeningFilm = false;
            _isStarting = true;
            _launcher.JoinRelay(code?.Trim());
        }

        public void JoinAddress(string address, ushort port)
        {
            _isNewWorld = _hasOpeningFilm = false;
            _isStarting = true;
            _launcher.JoinDirect(address?.Trim(), port);
        }

        public void Cancel()
        {
            _isNewWorld = _hasOpeningFilm = false;
            _isStarting = false;
            _launcher.Leave();
        }

        public void Dispose()
        {
            _launcher.StatusChanged -= HandleStatus;
        }

        private bool Start(WorldInfo world, PlayMode mode, bool isNewWorld)
        {
            _hasOpeningFilm = false;
            _isNewWorld = isNewWorld;
            _isStarting = true;
            switch (mode)
            {
                case PlayMode.HostOnline:
                    _launcher.HostRelay(new HostOptions(world.Seed));
                    break;
                case PlayMode.HostLan:
                    _launcher.HostDirect(new HostOptions(world.Seed));
                    break;
                default:
                    _launcher.StartOffline(new HostOptions(world.Seed, 1));
                    break;
            }
            // Offline starts at once and may have reported it before this returns.
            HandleStatus(_launcher.Status);
            return true;
        }

        private void HandleStatus(SessionStatus status)
        {
            if (!_isStarting)
            {
                return;
            }
            if (status.State == SessionState.Failed)
            {
                _isStarting = false;
                _isNewWorld = false;
                Failed?.Invoke(status.Error);
            }
            else if (status.State == SessionState.Running)
            {
                _isStarting = false;
                if (status.IsHost)
                {
                    _hasOpeningFilm = _isNewWorld;
                    _flow.GoTo(GameScene.Station);
                }
                _isNewWorld = false;
            }
        }
    }
}

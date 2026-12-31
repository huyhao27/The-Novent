using System;
using System.Net;
using UnityEngine;

namespace Novent.Core.Session
{
    /// <summary>
    /// Stand-in launcher for building menus before the netcode exists: logs every call and walks
    /// Status through Starting → Running (or Failed) without opening a connection. Relay joins only
    /// accept FakeJoinCode; Direct joins need an IP literal or "localhost".
    /// </summary>
    public sealed class FakeSessionLauncher : ISessionLauncher
    {
        public const string FakeJoinCode = "FAKE42";

        private const string LogPrefix = "[FakeSessionLauncher]";

        private readonly float _delaySeconds;
        private SessionError _nextError;
        // Bumped by every start and Leave so a delayed completion of an abandoned start is dropped.
        private int _attempt;

        /// <param name="delaySeconds">Simulated connect time so menus can show a spinner; 0 completes synchronously.</param>
        public FakeSessionLauncher(float delaySeconds = 0f)
        {
            _delaySeconds = Mathf.Max(0f, delaySeconds);
        }

        public SessionStatus Status { get; private set; } = SessionStatus.Idle;

        public event Action<SessionStatus> StatusChanged;

        /// <summary>The next start fails with this error instead of reaching Running.</summary>
        public void FailNext(SessionError error)
        {
            _nextError = error;
        }

        /// <summary>Drops a Running session as if the host vanished.</summary>
        public void SimulateDisconnect()
        {
            if (Status.State != SessionState.Running)
            {
                return;
            }
            Debug.Log($"{LogPrefix} SimulateDisconnect");
            SetStatus(WithState(Status, SessionState.Failed, SessionError.Disconnected));
        }

        public void StartOffline(HostOptions options)
        {
            Debug.Log($"{LogPrefix} StartOffline seed={options.WorldSeed}");
            Begin(SessionMode.Offline, true, null, 0, SessionError.None);
        }

        public void HostDirect(HostOptions options, ushort port = ISessionLauncher.DefaultPort)
        {
            Debug.Log($"{LogPrefix} HostDirect seed={options.WorldSeed} maxPlayers={options.MaxPlayers} port={port}");
            var error = port == 0 ? SessionError.InvalidAddress : SessionError.None;
            Begin(SessionMode.Direct, true, "127.0.0.1", port, error);
        }

        public void JoinDirect(string address, ushort port = ISessionLauncher.DefaultPort)
        {
            Debug.Log($"{LogPrefix} JoinDirect {address}:{port}");
            var trimmed = address?.Trim();
            var isValid = port != 0
                && (string.Equals(trimmed, "localhost", StringComparison.OrdinalIgnoreCase)
                    || IPAddress.TryParse(trimmed ?? string.Empty, out _));
            Begin(SessionMode.Direct, false, trimmed, port, isValid ? SessionError.None : SessionError.InvalidAddress);
        }

        public void HostRelay(HostOptions options)
        {
            Debug.Log($"{LogPrefix} HostRelay seed={options.WorldSeed} maxPlayers={options.MaxPlayers}");
            Begin(SessionMode.Relay, true, null, 0, SessionError.None);
        }

        public void JoinRelay(string joinCode)
        {
            Debug.Log($"{LogPrefix} JoinRelay code={joinCode}");
            var isKnown = string.Equals(joinCode?.Trim(), FakeJoinCode, StringComparison.OrdinalIgnoreCase);
            Begin(SessionMode.Relay, false, null, 0, isKnown ? SessionError.None : SessionError.RoomNotFound);
        }

        public void Leave()
        {
            if (Status.State == SessionState.Idle)
            {
                return;
            }
            Debug.Log($"{LogPrefix} Leave");
            _attempt++;
            SetStatus(WithState(Status, SessionState.Stopping, SessionError.None));
            SetStatus(SessionStatus.Idle);
        }

        private void Begin(SessionMode mode, bool isHost, string address, ushort port, SessionError inputError)
        {
            if (Status.State is SessionState.Starting or SessionState.Running or SessionState.Stopping)
            {
                Debug.LogWarning($"{LogPrefix} {mode} ignored: a session is already {Status.State}. Call Leave first.");
                return;
            }

            var attempt = ++_attempt;
            var error = inputError != SessionError.None ? inputError : _nextError;
            _nextError = SessionError.None;
            SetStatus(new SessionStatus(SessionState.Starting, mode, isHost, address, port, null, SessionError.None));

            if (_delaySeconds > 0f && error != SessionError.InvalidAddress)
            {
                CompleteAfterDelay(attempt, error);
            }
            else
            {
                Complete(error);
            }
        }

        private async void CompleteAfterDelay(int attempt, SessionError error)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(_delaySeconds);
            }
            catch (OperationCanceledException)
            {
                // Play mode stopped while "connecting"; nothing left to complete.
                return;
            }
            if (attempt == _attempt)
            {
                Complete(error);
            }
        }

        private void Complete(SessionError error)
        {
            if (error != SessionError.None)
            {
                SetStatus(WithState(Status, SessionState.Failed, error));
                return;
            }
            var joinCode = Status.Mode == SessionMode.Relay && Status.IsHost ? FakeJoinCode : null;
            SetStatus(new SessionStatus(
                SessionState.Running, Status.Mode, Status.IsHost, Status.Address, Status.Port, joinCode, SessionError.None));
        }

        private void SetStatus(SessionStatus status)
        {
            Status = status;
            Debug.Log($"{LogPrefix} -> {status}");
            StatusChanged?.Invoke(status);
        }

        private static SessionStatus WithState(SessionStatus status, SessionState state, SessionError error)
        {
            return new SessionStatus(state, status.Mode, status.IsHost, status.Address, status.Port, status.JoinCode, error);
        }
    }
}

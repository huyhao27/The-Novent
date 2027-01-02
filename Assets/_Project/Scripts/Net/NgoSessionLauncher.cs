using System;
using Novent.Gameplay.Shared.Trade;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Novent.Core;
using Novent.Core.Requests;
using Novent.Core.Scenes;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Visuals;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Novent.Net
{
    /// <summary>
    /// ISessionLauncher on Netcode for GameObjects + Unity Transport. Creates one NetworkManager for
    /// the whole run. While a session runs it registers an NgoSession as INetSession, and on clients
    /// plugs a forwarder into the RequestChannel so no client applies shared-state requests itself.
    /// </summary>
    public sealed class NgoSessionLauncher : ISessionLauncher, INetDiagnostics, IDisposable
    {
        private const string ProfilePreference = "novent.station-player-profile";
        private const char ProfileSeparator = '|';
        private const string SessionDataMessage = "Novent.SessionData";
        private const string LeaveMessage = "Novent.Leave";
        private const string LogPrefix = "[Net]";
        // DTLS: encrypted Relay traffic, supported on every desktop platform the game ships on.
        private const string RelayProtocol = "dtls";

        private readonly NetConfig _config;
        private readonly Dictionary<ulong, string> _playerProfiles = new();
        private readonly Dictionary<ulong, byte> _characters = new();
        private NetworkManager _network;
        private UnityTransport _transport;
        private NgoSession _session;
        private bool _ranInBackgroundBeforeSession;
        private RequestRelay _requestRelay;
        private StationStateNet _stationState;
        private CrewRelay _crewRelay;
        private StoryRelay _storyRelay;
        private StoryRelay _tradeRelay;
        private readonly Dictionary<ulong, (PlayerId Id, int Seat)> _members = new();
        private SeatBook _seats;
        private HostOptions _hostOptions;
        // Bumped by every start and Leave so a late timeout of an abandoned join is ignored.
        private int _attempt;
        private SessionError _pendingError;

        public NgoSessionLauncher(NetConfig config)
        {
            _config = config;
            UgsSignIn.BeginAtStartup();
        }

        public SessionStatus Status { get; private set; } = SessionStatus.Idle;

        public event Action<SessionStatus> StatusChanged;

        public float RoundTripMs =>
            _network != null && _network.IsConnectedClient && !_network.IsServer
                ? _transport.GetCurrentRtt(NetworkManager.ServerClientId)
                : 0f;

        /// <summary>The NetworkManager, once any session was started. Net-side code only.</summary>
        public NetworkManager Network => _network;

        public void StartOffline(HostOptions options)
        {
            // Bound to loopback and refusing every remote client in approval: solo still runs as a
            // host so gameplay code has one path for solo and co-op.
            StartHost(SessionMode.Offline, options, "127.0.0.1", 0, "127.0.0.1");
        }

        public void HostDirect(HostOptions options, ushort port = ISessionLauncher.DefaultPort)
        {
            if (!CanStart(SessionMode.Direct))
            {
                return;
            }
            if (port == 0)
            {
                Fail(SessionMode.Direct, true, SessionError.InvalidAddress);
                return;
            }
            StartHost(SessionMode.Direct, options, LocalAddress.FindLanIPv4(), port, "0.0.0.0");
        }

        public void JoinDirect(string address, ushort port = ISessionLauncher.DefaultPort)
        {
            if (!CanStart(SessionMode.Direct))
            {
                return;
            }
            var host = LocalAddress.NormalizeJoinAddress(address);
            if (host == null || port == 0)
            {
                Fail(SessionMode.Direct, false, SessionError.InvalidAddress);
                return;
            }

            EnsureNetworkManager();
            _transport.SetConnectionData(host, port);
            var attempt = BeginAttempt(new SessionStatus(
                SessionState.Starting, SessionMode.Direct, false, host, port, null, SessionError.None));
            Debug.Log($"{LogPrefix} Joining {host}:{port}");
            StartClient(attempt, SessionMode.Direct);
        }

        public async void HostRelay(HostOptions options)
        {
            if (!CanStart(SessionMode.Relay))
            {
                return;
            }
            EnsureNetworkManager();
            _hostOptions = options;
            var attempt = BeginAttempt(new SessionStatus(
                SessionState.Starting, SessionMode.Relay, true, null, 0, null, SessionError.None));
            try
            {
                await UgsSignIn.EnsureSignedInAsync();
                // The host's own slot is not a Relay connection.
                var allocation = await RelayService.Instance.CreateAllocationAsync(Math.Max(1, options.MaxPlayers - 1));
                var joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                if (attempt != _attempt)
                {
                    return;
                }
                _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, RelayProtocol));
                Debug.Log($"{LogPrefix} Hosting Relay, code {joinCode}, seed {options.WorldSeed}");
                if (!_network.StartHost())
                {
                    Fail(SessionMode.Relay, true, SessionError.ConnectionFailed);
                    return;
                }
                BeginSession(options.WorldSeed, null);
                SetStatus(new SessionStatus(SessionState.Running, SessionMode.Relay, true, null, 0, joinCode, SessionError.None));
            }
            catch (Exception exception)
            {
                // Left or restarted while waiting: the newer attempt owns the status now.
                if (attempt != _attempt)
                {
                    return;
                }
                Debug.LogWarning($"{LogPrefix} Relay host failed: {exception.Message}");
                Fail(SessionMode.Relay, true, ToSessionError(exception));
            }
        }

        public async void JoinRelay(string joinCode)
        {
            if (!CanStart(SessionMode.Relay))
            {
                return;
            }
            var code = joinCode?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code))
            {
                Fail(SessionMode.Relay, false, SessionError.RoomNotFound);
                return;
            }
            EnsureNetworkManager();
            var attempt = BeginAttempt(new SessionStatus(
                SessionState.Starting, SessionMode.Relay, false, null, 0, code, SessionError.None));
            try
            {
                await UgsSignIn.EnsureSignedInAsync();
                var allocation = await RelayService.Instance.JoinAllocationAsync(code);
                if (attempt != _attempt)
                {
                    return;
                }
                _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, RelayProtocol));
                Debug.Log($"{LogPrefix} Joining Relay code {code}");
                StartClient(attempt, SessionMode.Relay);
            }
            catch (Exception exception)
            {
                // Left or restarted while waiting: the newer attempt owns the status now.
                if (attempt != _attempt)
                {
                    return;
                }
                Debug.LogWarning($"{LogPrefix} Relay join failed: {exception.Message}");
                Fail(SessionMode.Relay, false, ToSessionError(exception));
            }
        }

        /// <summary>Relay and sign-in failures as the error the menu shows.</summary>
        public static SessionError ToSessionError(Exception exception)
        {
            return exception switch
            {
                RelayServiceException { Reason: RelayExceptionReason.JoinCodeNotFound or RelayExceptionReason.InvalidRequest
                    or RelayExceptionReason.AllocationNotFound or RelayExceptionReason.EntityNotFound } => SessionError.RoomNotFound,
                RelayServiceException { Reason: RelayExceptionReason.RequestTimeOut or RelayExceptionReason.GatewayTimeout } => SessionError.Timeout,
                _ => SessionError.ServiceUnavailable
            };
        }

        public void Leave()
        {
            if (Status.State == SessionState.Idle)
            {
                return;
            }
            _attempt++;
            if (_network == null || !_network.IsListening)
            {
                EndSession();
                SetStatus(SessionStatus.Idle);
                return;
            }
            if (!_network.IsServer && Status.State == SessionState.Running)
            {
                using var writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
                _network.CustomMessagingManager.SendNamedMessage(LeaveMessage, NetworkManager.ServerClientId,
                    writer, NetworkDelivery.ReliableSequenced);
            }
            SetStatus(WithState(SessionState.Stopping, SessionError.None));
            _network.Shutdown();
        }

        public void Dispose()
        {
            // A join still waiting for the host must not time out against a destroyed NetworkManager.
            _attempt++;
            if (_network == null)
            {
                return;
            }
            Unsubscribe();
            if (_network.IsListening)
            {
                _network.Shutdown(true);
            }
            EndSession();
            Object.Destroy(_network.gameObject);
            _network = null;
        }

        private void StartClient(int attempt, SessionMode mode)
        {
            _transport.ConnectTimeoutMS = _config != null ? _config.ConnectTimeoutMs : 1000;
            _transport.MaxConnectAttempts = _config != null ? _config.MaxConnectAttempts : 10;
            _network.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(
                Application.version + ProfileSeparator + LocalProfile() + ProfileSeparator + LocalCharacter());
            _network.CustomMessagingManager?.UnregisterNamedMessageHandler(SessionDataMessage);
            // Before the host's scene loads: a guest's own wake-up must not open there.
            if (Services.TryGet<ISyncedStory>(out var story))
            {
                story.ResetMirror();
            }
            if (!_network.StartClient())
            {
                Fail(mode, false, SessionError.ConnectionFailed);
                return;
            }
            _network.CustomMessagingManager.RegisterNamedMessageHandler(SessionDataMessage, HandleSessionData);
            WaitForSessionData(attempt);
        }

        private void StartHost(SessionMode mode, HostOptions options, string shownAddress, ushort port, string listenAddress)
        {
            if (!CanStart(mode))
            {
                return;
            }
            EnsureNetworkManager();
            _hostOptions = options;
            _transport.SetConnectionData(listenAddress, port, listenAddress);

            BeginAttempt(new SessionStatus(
                SessionState.Starting, mode, true, mode == SessionMode.Direct ? shownAddress : null, port, null, SessionError.None));
            Debug.Log($"{LogPrefix} Hosting {mode} on {listenAddress}:{port}, seed {options.WorldSeed}");
            if (!_network.StartHost())
            {
                // Usually the port is taken by another program or another game instance.
                Fail(mode, true, SessionError.ConnectionFailed);
                return;
            }
            BeginSession(options.WorldSeed, null);
            SetStatus(WithState(SessionState.Running, SessionError.None));
        }

        private bool CanStart(SessionMode mode)
        {
            if (Status.State is SessionState.Starting or SessionState.Running or SessionState.Stopping)
            {
                Debug.LogWarning($"{LogPrefix} {mode} ignored: a session is already {Status.State}. Call Leave first.");
                return false;
            }
            return true;
        }

        private int BeginAttempt(SessionStatus starting)
        {
            _pendingError = SessionError.None;
            SetStatus(starting);
            return ++_attempt;
        }

        private void EnsureNetworkManager()
        {
            if (_network != null)
            {
                return;
            }
            var root = new GameObject("[Network]");
            Object.DontDestroyOnLoad(root);
            _transport = root.AddComponent<UnityTransport>();
            // A guest that loads a scene for a second falls behind the default 128.
            _transport.MaxPacketQueueSize = 512;
            _network = root.AddComponent<NetworkManager>();
            // AddComponent leaves NetworkConfig null; the Inspector normally creates it.
            var config = _network.NetworkConfig ??= new NetworkConfig();
            config.NetworkTransport = _transport;
            config.ConnectionApproval = true;
            config.PlayerPrefab = _config != null ? _config.PlayerPrefab : null;
            config.EnableSceneManagement = true;
            // Host and clients must know the same prefabs or spawned objects fail on clients.
            if (_config != null && _config.NetworkPrefabs != null)
            {
                config.Prefabs.NetworkPrefabsLists.Add(_config.NetworkPrefabs);
            }

            _network.ConnectionApprovalCallback = HandleApproval;
            _network.OnConnectionEvent += HandleConnectionEvent;
            _network.OnClientStopped += HandleStopped;
        }

        private void Unsubscribe()
        {
            _network.ConnectionApprovalCallback = null;
            _network.OnConnectionEvent -= HandleConnectionEvent;
            _network.OnClientStopped -= HandleStopped;
        }

        private void HandleApproval(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = _network.NetworkConfig.PlayerPrefab != null;
            response.Approved = true;
            if (request.ClientNetworkId == NetworkManager.ServerClientId)
            {
                return;
            }

            var payload = Encoding.UTF8.GetString(request.Payload ?? Array.Empty<byte>()).Split(ProfileSeparator);
            var profile = Guid.Empty;
            byte character = 0;
            string reason = null;
            if (Status.Mode == SessionMode.Offline)
            {
                reason = DisconnectReasons.Offline;
            }
            else if (payload.Length != 3 || payload[0] != Application.version
                || !Guid.TryParseExact(payload[1], "N", out profile)
                || !byte.TryParse(payload[2], out character) || character >= CharacterRoster.Count)
            {
                reason = DisconnectReasons.VersionMismatch;
            }
            else if (!DropEarlierConnection(profile.ToString("N"))
                && _network.ConnectedClientsIds.Count >= _hostOptions.MaxPlayers)
            {
                reason = DisconnectReasons.RoomFull;
            }
            else if (_seats == null || !_seats.TryJoin(profile.ToString("N"), Time.realtimeSinceStartupAsDouble,
                    out var player, out var seat))
            {
                reason = DisconnectReasons.RoomFull;
            }
            else
            {
                _members[request.ClientNetworkId] = (player, seat);
                _playerProfiles[request.ClientNetworkId] = profile.ToString("N");
                _characters[request.ClientNetworkId] = character;
                // NGO can serialize the initial world before it reports ClientConnected.
                if (_stationState != null)
                {
                    _stationState.Refresh();
                }
            }

            if (reason != null)
            {
                Debug.Log($"{LogPrefix} Rejected client {request.ClientNetworkId}: {reason}");
                response.Approved = false;
                response.CreatePlayerObject = false;
                response.Reason = reason;
            }
        }

        // A machine that lost its connection can be back before the host has noticed.
        private bool DropEarlierConnection(string profile)
        {
            foreach (var pair in _playerProfiles)
            {
                if (pair.Value != profile || pair.Key == NetworkManager.ServerClientId)
                {
                    continue;
                }

                var old = pair.Key;
                _seats?.Leave(profile, Time.realtimeSinceStartupAsDouble);
                _session?.Drop(old);
                _playerProfiles.Remove(old);
                _characters.Remove(old);
                _members.Remove(old);
                _network.DisconnectClient(old);
                return true;
            }

            return false;
        }

        private static byte LocalCharacter()
        {
            return Services.TryGet<ICharacterChoice>(out var choice) ? CharacterRoster.IndexOf(choice.LocalCharacterId) : (byte)0;
        }

        /// <summary>Dev only: a second game on one machine is its own player under this name.</summary>
        public string ProfileName { get; set; }

        private string LocalProfile()
        {
            if (ProfileName != null)
            {
                using var md5 = MD5.Create();
                return new Guid(md5.ComputeHash(Encoding.UTF8.GetBytes(ProfileName))).ToString("N");
            }
            var profile = PlayerPrefs.GetString(ProfilePreference);
            if (Guid.TryParseExact(profile, "N", out _))
            {
                return profile;
            }
            profile = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(ProfilePreference, profile);
            PlayerPrefs.Save();
            return profile;
        }

        private void HandleConnectionEvent(NetworkManager network, ConnectionEventData data)
        {
            if (data.EventType == ConnectionEvent.ClientConnected && network.IsServer && data.ClientId != NetworkManager.ServerClientId)
            {
                foreach (var id in network.ConnectedClientsIds)
                {
                    if (id != NetworkManager.ServerClientId)
                    {
                        SendSessionData(id);
                    }
                }
            }
            else if (data.EventType == ConnectionEvent.ClientDisconnected && network.IsServer)
            {
                // Runs before the session drops the player, so the profile is still known.
                if (_playerProfiles.TryGetValue(data.ClientId, out var profile))
                {
                    _seats?.Leave(profile, Time.realtimeSinceStartupAsDouble);
                }
                if (_session == null)
                {
                    _members.Remove(data.ClientId);
                    _playerProfiles.Remove(data.ClientId);
                    _characters.Remove(data.ClientId);
                }
            }
            else if (data.EventType == ConnectionEvent.ClientDisconnected && data.ClientId == network.LocalClientId)
            {
                // Keep a reason already decided here (the join timeout) over the generic one.
                if (_pendingError == SessionError.None)
                {
                    var fallback = Status.State == SessionState.Running ? SessionError.Disconnected : SessionError.ConnectionFailed;
                    _pendingError = DisconnectReasons.ToError(network.DisconnectReason, fallback);
                }
            }
        }

        // The host tells a new client the world seed and who is already in, before the client reports Running.
        private void SendSessionData(ulong clientId)
        {
            var ids = _network.ConnectedClientsIds;
            using var writer = new FastBufferWriter(
                sizeof(int) * 2 + (sizeof(ulong) * 2 + sizeof(byte) * 2) * ids.Count, Allocator.Temp);
            writer.WriteValueSafe(_hostOptions.WorldSeed);
            writer.WriteValueSafe(ids.Count);
            for (var i = 0; i < ids.Count; i++)
            {
                writer.WriteValueSafe(ids[i]);
                writer.WriteValueSafe(_characters.TryGetValue(ids[i], out var index) ? index : (byte)0);
                var member = _members.TryGetValue(ids[i], out var known) ? known : (new PlayerId(ids[i]), 0);
                writer.WriteValueSafe(member.Item1.Value);
                writer.WriteValueSafe((byte)member.Item2);
            }
            _network.CustomMessagingManager.SendNamedMessage(SessionDataMessage, clientId, writer, NetworkDelivery.Reliable);
        }

        private void HandleSessionData(ulong senderId, FastBufferReader reader)
        {
            if (_network.IsServer || senderId != NetworkManager.ServerClientId
                || Status.State is not (SessionState.Starting or SessionState.Running))
            {
                return;
            }
            reader.ReadValueSafe(out int seed);
            reader.ReadValueSafe(out int count);
            var ids = new List<ulong>(count);
            for (var i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out ulong id);
                reader.ReadValueSafe(out byte index);
                reader.ReadValueSafe(out ulong player);
                reader.ReadValueSafe(out byte seat);
                ids.Add(id);
                _characters[id] = index;
                _members[id] = (new PlayerId(player), seat);
            }
            if (Status.State == SessionState.Starting)
            {
                BeginSession(seed, ids);
                SetStatus(WithState(SessionState.Running, SessionError.None));
            }
            else
            {
                _session?.AddKnownPlayers(ids);
            }
        }

        private async void WaitForSessionData(int attempt)
        {
            var timeout = _config != null ? _config.SessionDataTimeoutSeconds : 10f;
            var transportWait = (_transport.ConnectTimeoutMS * _transport.MaxConnectAttempts) / 1000f;
            try
            {
                await Awaitable.WaitForSecondsAsync(transportWait + timeout);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (attempt == _attempt && Status.State == SessionState.Starting && _network != null)
            {
                Debug.LogWarning($"{LogPrefix} Join timed out.");
                _pendingError = SessionError.Timeout;
                _network.Shutdown();
            }
        }

        private void HandleStopped(bool wasHost)
        {
            var wasStopping = Status.State == SessionState.Stopping;
            EndSession();
            if (wasStopping || Status.State == SessionState.Idle)
            {
                SetStatus(SessionStatus.Idle);
                return;
            }
            var error = _pendingError != SessionError.None
                ? _pendingError
                : Status.State == SessionState.Running ? SessionError.Disconnected : SessionError.ConnectionFailed;
            SetStatus(WithState(SessionState.Failed, error));
        }

        private void BeginSession(int seed, IEnumerable<ulong> knownClients)
        {
            if (_network.IsServer)
            {
                _characters[NetworkManager.ServerClientId] = LocalCharacter();
                // Not by profile: a second game on this machine shares it and must not get this seat.
                _seats = new SeatBook(_hostOptions.MaxPlayers);
                _seats.TryJoin("host", Time.realtimeSinceStartupAsDouble, out var host, out var seat);
                _members[NetworkManager.ServerClientId] = (host, seat);
            }
            _session = new NgoSession(_network, seed, _playerProfiles, _characters, _members);
            if (_network.IsServer)
            {
                _network.CustomMessagingManager.RegisterNamedMessageHandler(LeaveMessage, HandleLeave);
            }
            // The host must keep stepping when either player switches windows.
            _ranInBackgroundBeforeSession = Application.runInBackground;
            _session.PlayerJoined += HandleBackgroundCrewChanged;
            _session.PlayerLeft += HandleBackgroundCrewChanged;
            if (knownClients != null)
            {
                _session.AddKnownPlayers(knownClients);
            }
            HandleBackgroundCrewChanged(_session.LocalPlayer);
            Services.Unregister<INetSession>();
            Services.Register<INetSession>(_session);
            if (Services.TryGet<RequestChannel>(out var requests))
            {
                _requestRelay = new RequestRelay(_network, requests, _session.PlayerOf, _members.ContainsKey);
            }
            _crewRelay = new CrewRelay(_network, _session.PlayerOf);
            _storyRelay = new StoryRelay(_network, _session.PlayerOf);
            if (Services.TryGet<ISyncedTrade>(out var trade))
            {
                _tradeRelay = new StoryRelay(_network, "Novent.Trade", trade.WriteSync, trade.ReadSync, trade.ClearSync);
            }
            if (Services.TryGet<SceneLoader>(out var scenes))
            {
                // Clients never load gameplay scenes themselves; NGO moves them with the host.
                scenes.NetworkLoader = _network.IsServer ? new NgoSceneLoader(_network) : null;
            }
            _network.SceneManager.OnSceneEvent += HandleSceneEvent;
            SpawnWorldState();
            Debug.Log($"{LogPrefix} Session: local {_session.LocalPlayer}, {_session.Players.Count} player(s), seed {seed}, scene {SceneManager.GetActiveScene().name}");
        }

        private void HandleLeave(ulong sender, FastBufferReader reader)
        {
            if (sender != NetworkManager.ServerClientId && _playerProfiles.TryGetValue(sender, out var profile))
            {
                _seats.Leave(profile, Time.realtimeSinceStartupAsDouble);
                _session.Drop(sender, isVoluntary: true);
                _network.DisconnectClient(sender);
            }
        }

        private void HandleBackgroundCrewChanged(PlayerId _)
        {
            Application.runInBackground = _ranInBackgroundBeforeSession || !INetSession.IsAlone(_session);
        }

        private void EndSession()
        {
            _playerProfiles.Clear();
            _characters.Clear();
            _members.Clear();
            _seats = null;
            _stationState = null;
            if (_session == null)
            {
                return;
            }
            var seed = _session.WorldSeed;
            if (_network.SceneManager != null)
            {
                _network.SceneManager.OnSceneEvent -= HandleSceneEvent;
            }
            _network.CustomMessagingManager?.UnregisterNamedMessageHandler(LeaveMessage);
            _session.PlayerJoined -= HandleBackgroundCrewChanged;
            _session.PlayerLeft -= HandleBackgroundCrewChanged;
            _session.Dispose();
            _session = null;
            Application.runInBackground = _ranInBackgroundBeforeSession;
            Services.Unregister<INetSession>();
            Services.Register<INetSession>(new OfflineSession(seed));
            _requestRelay?.Dispose();
            _requestRelay = null;
            _crewRelay?.Dispose();
            _crewRelay = null;
            _storyRelay?.Dispose();
            _storyRelay = null;
            _tradeRelay?.Dispose();
            _tradeRelay = null;
            if (Services.TryGet<SceneLoader>(out var scenes))
            {
                scenes.NetworkLoader = null;
            }
        }

        // Host only. Kept across scene loads; clients (late joiners too) get it with the first sync.
        private void SpawnWorldState()
        {
            if (!_network.IsServer)
            {
                return;
            }
            var prefab = _config != null ? _config.WorldStatePrefab : null;
            if (prefab == null || prefab.GetComponent<NetworkObject>() == null)
            {
                Debug.LogWarning($"{LogPrefix} NetConfig has no World State prefab with a NetworkObject; shared state (day…) will not reach clients.");
                return;
            }
            var world = Object.Instantiate(prefab);
            _stationState = world.GetComponent<StationStateNet>();
            world.GetComponent<NetworkObject>().Spawn(destroyWithScene: false);
        }

        private void HandleSceneEvent(SceneEvent sceneEvent)
        {
            if (sceneEvent.SceneEventType == SceneEventType.LoadComplete && sceneEvent.ClientId == _network.LocalClientId)
            {
                Debug.Log($"{LogPrefix} Scene loaded: {sceneEvent.SceneName}");
            }
        }

        private void Fail(SessionMode mode, bool isHost, SessionError error)
        {
            _attempt++;
            if (_network != null && _network.IsListening)
            {
                _pendingError = error;
                _network.Shutdown();
                return;
            }
            SetStatus(new SessionStatus(SessionState.Failed, mode, isHost, Status.Address, Status.Port, null, error));
        }

        private void SetStatus(SessionStatus status)
        {
            Status = status;
            if (Services.TryGet<RequestChannel>(out var channel))
            {
                channel.IsClosed = status.State == SessionState.Stopping
                    || status.State == SessionState.Starting && !status.IsHost;
            }
            Debug.Log($"{LogPrefix} -> {status}");
            StatusChanged?.Invoke(status);
        }

        private SessionStatus WithState(SessionState state, SessionError error)
        {
            return new SessionStatus(state, Status.Mode, Status.IsHost, Status.Address, Status.Port, Status.JoinCode, error);
        }
    }
}

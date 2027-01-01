using Novent.Core;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Novent.DevTools
{
    /// <summary>
    /// Dev builds and the Editor only (the whole assembly is compiled out of release builds):
    /// a corner overlay with role, players and ping, and an F1 cheat menu whose commands go to the
    /// host as requests. Created automatically after the first scene loads.
    /// </summary>
    public sealed class DevToolsOverlay : MonoBehaviour
    {
        private static readonly string[] s_milestones =
        {
            GameIds.MilestoneMoored, GameIds.MilestoneCinder, GameIds.MilestoneIngrid, GameIds.MilestoneWorkshop,
            GameIds.MilestoneLinh, GameIds.MilestoneFirstCall, GameIds.MilestoneFirstOrder, GameIds.MilestoneChapterEnd
        };

        private static readonly string[] s_rooms =
        {
            GameIds.RoomMooring, GameIds.RoomWorkshop, GameIds.RoomComms, GameIds.RoomPort, GameIds.RoomEngine
        };

        private InputAction _toggleMenu;
        private DevCheatHandler _handler;
        private ISessionLauncher _launcher;
        private IRequestChannel _requests;
        private bool _isMenuOpen;
        // Ids are the ones in Assets/_Project/Content/Tables (RES-101, TOL-602, BPR-111...).
        private string _itemId = "RES-101";
        private string _amount = "10";
        private int _milestone;
        private int _room;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var root = new GameObject("[DevTools]");
            DontDestroyOnLoad(root);
            root.AddComponent<DevToolsOverlay>();
        }

        private void Awake()
        {
            // Dev-only key outside the game's actions asset, so release builds carry no cheat binding.
            // Created before the service lookups so OnEnable/OnDestroy still work if one of them throws.
            _toggleMenu = new InputAction("DevMenu", InputActionType.Button, "<Keyboard>/f1");
            _launcher = Services.Get<ISessionLauncher>();
            _requests = Services.Get<IRequestChannel>();
            _handler = new DevCheatHandler(_requests, () => Services.TryGet<IDayCycleAuthority>(out var day) ? day : null);
        }

        private void OnEnable()
        {
            _toggleMenu.performed += HandleToggleMenu;
            _toggleMenu.Enable();
        }

        private void OnDisable()
        {
            _toggleMenu.performed -= HandleToggleMenu;
            _toggleMenu.Disable();
        }

        private void OnDestroy()
        {
            _handler?.Dispose();
            _toggleMenu.Dispose();
        }

        private void HandleToggleMenu(InputAction.CallbackContext context)
        {
            _isMenuOpen = !_isMenuOpen;
        }

        private void OnGUI()
        {
            if (Debug.isDebugBuild)
            {
                DrawOverlay();
            }
            if (_isMenuOpen)
            {
                DrawMenu();
            }
        }

        private void DrawOverlay()
        {
            var status = _launcher.Status;
            var session = Services.Get<INetSession>();
            var role = status.State != SessionState.Running ? "No session" : status.IsHost ? "Host" : "Client";
            var ping = Services.TryGet<INetDiagnostics>(out var net) ? $"{net.RoundTripMs:0} ms" : "-";
            var day = Services.TryGet<IDayCycle>(out var cycle) ? $"  Day {cycle.Day} {cycle.Phase}" : "";
            GUI.Label(
                new Rect(Screen.width - 330, Screen.height - 24, 320, 22),
                $"{role} {status.Mode}  Players {session.Players.Count}  Ping {ping}{day}  [F1]");
        }

        private void DrawMenu()
        {
            GUILayout.BeginArea(new Rect(Screen.width - 260, 40, 250, 390), GUI.skin.box);
            GUILayout.Label("Dev cheats (sent to the host)");
            if (GUILayout.Button("Next phase"))
            {
                Send(DevCheat.NextPhase);
            }
            if (GUILayout.Button("Next day"))
            {
                Send(DevCheat.NextDay);
            }
            GUILayout.BeginHorizontal();
            _itemId = GUILayout.TextField(_itemId, GUILayout.Width(120));
            _amount = GUILayout.TextField(_amount, GUILayout.Width(50));
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Add item"))
            {
                Send(DevCheat.AddItem);
            }
            if (GUILayout.Button("Add Tally"))
            {
                Send(DevCheat.AddTally);
            }
            DrawPicker("Reach", DevCheat.ReachMilestone, s_milestones, ref _milestone);
            DrawPicker("Repair", DevCheat.RepairRoom, s_rooms, ref _room);
            if (GUILayout.Button("Teleport to origin"))
            {
                Send(DevCheat.Teleport);
            }
            if (GUILayout.Button("Toggle infinite Oxy"))
            {
                Send(DevCheat.ToggleInfiniteOxygen);
            }
            TripPreview.HasActorShadows = GUILayout.Toggle(TripPreview.HasActorShadows, "Actor silhouettes (local)");
            GUILayout.EndArea();
        }

        private void DrawPicker(string verb, DevCheat cheat, string[] ids, ref int index)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(28)))
            {
                index = (index + ids.Length - 1) % ids.Length;
            }
            if (GUILayout.Button($"{verb} {ids[index]}"))
            {
                Send(cheat, ids[index]);
            }
            if (GUILayout.Button(">", GUILayout.Width(28)))
            {
                index = (index + 1) % ids.Length;
            }
            GUILayout.EndHorizontal();
        }

        private void Send(DevCheat cheat)
        {
            Send(cheat, _itemId);
        }

        private void Send(DevCheat cheat, string id)
        {
            _requests.Send(new DevCheatRequest
            {
                Cheat = cheat,
                ItemId = id,
                Amount = int.TryParse(_amount, out var amount) ? amount : 1,
                Position = Vector3.zero
            });
        }
    }
}

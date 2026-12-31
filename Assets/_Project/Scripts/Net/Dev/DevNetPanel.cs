using System;
using System.Text;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Session;
using UnityEngine;

namespace Novent.Net.Dev
{
    /// <summary>
    /// Test buttons for the Net module (Scenes/Dev/Net_Test). Command line for two-instance tests:
    /// "-novent-host [port]" hosts by IP, "-novent-join address [port]" joins, "-novent-join-code CODE" joins by Relay.
    /// </summary>
    public sealed class DevNetPanel : MonoBehaviour
    {
        [SerializeField] private string _address = "127.0.0.1";
        [SerializeField] private string _port = "7777";
        [SerializeField] private int _worldSeed = 12345;
        [SerializeField] private string _joinCode = "";

        private ISessionLauncher _launcher;
        private INetSession _sessionForDisplay;
        private readonly StringBuilder _text = new();

        private void Start()
        {
            _launcher = Services.Get<ISessionLauncher>();
            RunCommandLine(Environment.GetCommandLineArgs());
        }

        private void RunCommandLine(string[] args)
        {
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] == "-novent-host")
                {
                    _launcher.HostDirect(new HostOptions(_worldSeed), ParsePort(args, i + 1));
                }
                else if (args[i] == "-novent-join-code" && i + 1 < args.Length)
                {
                    _launcher.JoinRelay(args[i + 1]);
                }
                else if (args[i] == "-novent-join" && i + 1 < args.Length)
                {
                    _launcher.JoinDirect(args[i + 1], ParsePort(args, i + 2));
                }
            }
        }

        private static ushort ParsePort(string[] args, int index)
        {
            return index < args.Length && ushort.TryParse(args[index], out var port) ? port : ISessionLauncher.DefaultPort;
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 360, 520), GUI.skin.box);
            var status = _launcher.Status;
            GUILayout.Label($"State: {status.State}  Mode: {status.Mode}  Host: {status.IsHost}");
            GUILayout.Label($"Address: {status.Address}:{status.Port}  Code: {status.JoinCode}  Error: {status.Error}");
            _sessionForDisplay = Services.Get<INetSession>();
            _text.Clear().Append("Players: ");
            foreach (var player in _sessionForDisplay.Players)
            {
                _text.Append(player.Value).Append(' ');
            }
            GUILayout.Label(_text.ToString());
            GUILayout.Label($"Local: {_sessionForDisplay.LocalPlayer.Value}  Seed: {_sessionForDisplay.WorldSeed}");

            GUILayout.BeginHorizontal();
            GUILayout.Label("IP", GUILayout.Width(20));
            _address = GUILayout.TextField(_address, GUILayout.Width(140));
            GUILayout.Label("Port", GUILayout.Width(30));
            _port = GUILayout.TextField(_port, GUILayout.Width(60));
            GUILayout.EndHorizontal();

            var port = ushort.TryParse(_port, out var parsed) ? parsed : (ushort)0;
            if (GUILayout.Button("Offline"))
            {
                _launcher.StartOffline(new HostOptions(_worldSeed));
            }
            if (GUILayout.Button("Host IP"))
            {
                _launcher.HostDirect(new HostOptions(_worldSeed), port);
            }
            if (GUILayout.Button("Join IP"))
            {
                _launcher.JoinDirect(_address, port);
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Code", GUILayout.Width(40));
            _joinCode = GUILayout.TextField(_joinCode, GUILayout.Width(120));
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Host Relay"))
            {
                _launcher.HostRelay(new HostOptions(_worldSeed));
            }
            if (GUILayout.Button("Join Relay"))
            {
                _launcher.JoinRelay(_joinCode);
            }
            if (status.Error != SessionError.None)
            {
                GUILayout.Label(SessionErrorText.ToPlayerText(status.Error));
            }
            if (GUILayout.Button("Leave"))
            {
                _launcher.Leave();
            }
            GUILayout.EndArea();
        }
    }
}

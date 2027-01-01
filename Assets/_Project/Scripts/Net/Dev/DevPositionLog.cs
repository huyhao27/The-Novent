using System;
using System.Text;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Novent.Net.Dev
{
    /// <summary>Every two seconds, where this machine sees everyone: two logs side by side show whether they agree.</summary>
    public sealed class DevPositionLog : MonoBehaviour
    {
        private const float Seconds = 2f;

        private readonly StringBuilder _line = new();
        private float _next;

        private void Update()
        {
            if (Time.realtimeSinceStartup < _next || !Services.TryGet<INetSession>(out var session))
            {
                return;
            }
            _next = Time.realtimeSinceStartup + Seconds;

            var me = session.LocalPlayer;
            _line.Clear();
            _line.Append("[Pos] ").Append(DateTime.Now.ToString("HH:mm:ss"))
                .Append(" me=").Append(me).Append(" seat=").Append((session as ISeats)?.SeatOf(me) ?? 0)
                .Append(" players=").Append(session.Players.Count)
                .Append(" scene=").Append(SceneManager.GetActiveScene().name);
            if (Services.TryGet<IFlyers>(out var flyers) && flyers.Local != null)
            {
                _line.Append(" flying=").Append(flyers.Local.Position);
                foreach (var flyer in flyers.All)
                {
                    if (flyer != flyers.Local)
                    {
                        _line.Append(" sees ").Append(flyer.Owner).Append(" flying=").Append(flyer.Position);
                    }
                }
            }
            else if (Services.TryGet<IWalker>(out var walker) && walker.IsActive)
            {
                _line.Append(" walking=").Append(walker.Position);
            }
            if (Services.TryGet<IRemoteWalkers>(out var others))
            {
                foreach (var other in others.All)
                {
                    _line.Append(" sees ").Append(other.Owner).Append(" walking=").Append(other.Position)
                        .Append(" in ").Append(other.Place);
                }
            }
            AppendTrip(session);
            Debug.Log(_line.ToString());
        }

        private void AppendTrip(INetSession session)
        {
            if (!Services.TryGet<IExpedition>(out var expedition) || expedition.Current == null)
            {
                return;
            }
            if (Services.TryGet<ITripMap>(out var map) && map.Current != null)
            {
                var taken = 0;
                foreach (var node in map.Current.Nodes)
                {
                    taken += node.IsDone ? 1 : 0;
                }
                _line.Append(" nodes-taken=").Append(taken);
            }
            if (Services.TryGet<ICreatures>(out var creatures))
            {
                _line.Append(" creatures=").Append(creatures.Active.Count);
            }
            foreach (var player in session.Players)
            {
                if (expedition.IsHome(player))
                {
                    _line.Append(" home=").Append(player);
                }
            }
        }
    }
}

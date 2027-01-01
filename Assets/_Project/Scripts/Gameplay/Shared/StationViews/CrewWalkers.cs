using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Core;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Shared.StationViews
{
    /// <summary>The bodies of the other players who are on foot in this scene.</summary>
    public sealed class CrewWalkers
    {
        private readonly Dictionary<PlayerId, (string Character, ICharacterVisual Body, WalkerView View)> _shown = new();
        private readonly List<PlayerId> _gone = new();
        private readonly Transform _root;
        private readonly string _place;
        private readonly Color _accent;
        private readonly Action<Transform> _lift;

        /// <param name="place">GameScene name of the scene that draws them.</param>
        public CrewWalkers(Transform root, string place, Color accent, Action<Transform> lift)
        {
            _root = root;
            _place = place;
            _accent = accent;
            _lift = lift;
        }

        /// <param name="shareAt">How much of the space at a place is on screen, 0 to 1. Null = always all of it.</param>
        public void Refresh(Func<Vector2, float> shareAt = null)
        {
            if (!Services.TryGet<IRemoteWalkers>(out var others))
            {
                return;
            }
            for (var i = 0; i < others.All.Count; i++)
            {
                var walker = others.All[i];
                if (walker.Place != _place)
                {
                    continue;
                }
                if (!_shown.TryGetValue(walker.Owner, out var shown) || shown.Character != walker.CharacterId)
                {
                    shown.Body?.Release();
                    var body = Services.Get<IVisualFactory>().CreateCharacter(_root, walker.CharacterId, _accent);
                    _lift(body.Root);
                    shown = (walker.CharacterId, body,
                        new WalkerView(walker, Services.Get<ISimulation>(), body, walker.CharacterId));
                    _shown[walker.Owner] = shown;
                }
                shown.View.Refresh();
                if (shareAt == null)
                {
                    continue;
                }
                var share = shareAt(shown.View.Position);
                shown.Body.SetVisible(walker.IsActive && share > 0f);
                shown.Body.SetAlpha(share);
            }
            Drop(others);
        }

        public bool TryGetView(PlayerId player, out WalkerView view)
        {
            if (_shown.TryGetValue(player, out var shown))
            {
                view = shown.View;
                return true;
            }
            view = null;
            return false;
        }

        private void Drop(IRemoteWalkers others)
        {
            if (_shown.Count == 0)
            {
                return;
            }
            _gone.Clear();
            foreach (var player in _shown.Keys)
            {
                var isHere = false;
                for (var i = 0; i < others.All.Count; i++)
                {
                    isHere |= others.All[i].Owner == player && others.All[i].Place == _place;
                }
                if (!isHere)
                {
                    _gone.Add(player);
                }
            }
            foreach (var player in _gone)
            {
                _shown[player].Body.Release();
                _shown.Remove(player);
            }
        }
    }
}

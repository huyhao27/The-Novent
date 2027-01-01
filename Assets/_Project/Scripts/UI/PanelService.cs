using System;
using System.Collections.Generic;
using Novent.UI.Menu;
using Novent.UI.Menu.Opening;
using Novent.UI.Theme;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.UI
{
    /// <summary>
    /// Opens panels by type, instantiating each prefab once on first use, and keeps them in a
    /// stack so Back closes the top one. Registered by UIRoot for the lifetime of its scene.
    /// </summary>
    public sealed class PanelService : IDisposable
    {
        private readonly PanelRegistry _registry;
        private readonly Transform _parent;
        private readonly Dictionary<Type, Panel> _instances = new();
        private readonly List<Panel> _stack = new();
        private readonly PanelGate _gate = new();
        private readonly PanelSounds _sounds = new();

        public PanelService(PanelRegistry registry, Transform parent)
        {
            _registry = registry;
            _parent = parent;
        }

        internal TMP_FontAsset FilmFont
        {
            get
            {
                var menu = _registry != null ? _registry.Find<HowToPlayPanel>() : null;
                var text = menu != null ? menu.GetComponentInChildren<ThemedText>(true) : null;
                return text != null ? text.ThemeFont : TMP_Settings.defaultFontAsset;
            }
        }

        internal void PlayOpeningFilm()
        {
            if (!_instances.ContainsKey(typeof(OpeningFilmPanel)))
            {
                var panel = OpeningFilmPanel.Stretch(_parent, "Opening film").gameObject.AddComponent<OpeningFilmPanel>();
                panel.Attach(this);
                panel.HideImmediate();
                _instances.Add(typeof(OpeningFilmPanel), panel);
            }
            Open<OpeningFilmPanel>();
        }

        public Panel Top
        {
            get
            {
                PruneDestroyed();
                return _stack.Count > 0 ? _stack[^1] : null;
            }
        }

        /// <param name="prepare">Runs on the instance before it opens, to hand it what to show.</param>
        public T Open<T>(Action<T> prepare = null) where T : Panel
        {
            var panel = GetOrCreate<T>();
            prepare?.Invoke(panel);
            if (panel.Layer == PanelLayer.Screen)
            {
                var top = Top;
                if (top != null && top != panel)
                {
                    top.RememberFocus();
                }
                _stack.Remove(panel);
                _stack.Add(panel);
            }
            if (!panel.IsOpen)
            {
                panel.Open();
            }
            Arrange(panel);
            ApplyStack();
            panel.TakeFocus();
            return panel;
        }

        public void Close<T>() where T : Panel
        {
            if (_instances.TryGetValue(typeof(T), out var panel))
            {
                Close(panel);
            }
        }

        public void Close(Panel panel)
        {
            if (panel == null || !panel.IsOpen)
            {
                return;
            }
            var wasTop = Top == panel;
            _stack.Remove(panel);
            panel.Close();
            ApplyStack();
            var top = Top;
            if (wasTop && top != null)
            {
                top.TakeFocus();
            }
        }

        /// <summary>Closes the top panel if it allows it. Returns true when Back was consumed by the UI.</summary>
        public bool Back()
        {
            var top = Top;
            if (top == null)
            {
                return false;
            }
            if (!top.TryHandleBack() && top.CloseOnBack)
            {
                Close(top);
            }
            return true;
        }

        public bool IsOpen<T>() where T : Panel
        {
            return OpenPanel<T>() != null;
        }

        internal T OpenPanel<T>() where T : Panel
        {
            return _instances.TryGetValue(typeof(T), out var panel) && panel != null && panel.IsOpen ? (T)panel : null;
        }

        /// <summary>Re-checks input and pause; call once a frame, since players join and scenes load.</summary>
        public void Refresh()
        {
            PruneDestroyed();
            ApplyStack();
            _sounds.Follow(_stack.Count > 0 ? _stack[^1].GetType() : null);
        }

        /// <summary>Gives back input and pause. The panels themselves go with their scene.</summary>
        public void Dispose()
        {
            _stack.Clear();
            _gate.Release();
        }

        private void ApplyStack()
        {
            _gate.Apply(_stack);
            var takesInput = false;
            var isCovered = false;
            for (var i = _stack.Count - 1; i >= 0; i--)
            {
                var panel = _stack[i];
                if (panel == null)
                {
                    continue;
                }
                panel.SetCovered(isCovered);
                isCovered |= panel.IsFullScreen;
                takesInput |= panel.TakesInput;
            }
            foreach (var panel in _instances.Values)
            {
                if (panel != null && panel.Layer == PanelLayer.Hud)
                {
                    panel.SetCovered(takesInput || isCovered);
                }
            }
        }

        // HUD stays behind screens and overlays in front, whatever order they were opened in.
        private void Arrange(Panel opened)
        {
            if (opened.Layer == PanelLayer.Hud)
            {
                opened.transform.SetAsFirstSibling();
                return;
            }
            opened.transform.SetAsLastSibling();
            if (opened is OpeningFilmPanel)
            {
                // The film covers the overlay as well as the menu and station HUD.
                return;
            }
            if (opened.Layer == PanelLayer.Overlay)
            {
                return;
            }
            foreach (var panel in _instances.Values)
            {
                if (panel != null && panel.Layer == PanelLayer.Overlay)
                {
                    panel.transform.SetAsLastSibling();
                }
            }
        }

        // A panel destroyed by something else (its scene object removed) must not block Back/Esc
        // or be returned from the cache; "== null" is Unity's destroyed-object check.
        private void PruneDestroyed()
        {
            for (var i = _stack.Count - 1; i >= 0; i--)
            {
                if (_stack[i] == null)
                {
                    _stack.RemoveAt(i);
                }
            }
        }

        private T GetOrCreate<T>() where T : Panel
        {
            if (_instances.TryGetValue(typeof(T), out var existing) && existing != null)
            {
                return (T)existing;
            }
            var prefab = _registry != null ? _registry.Find<T>() : null;
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    $"Panel {typeof(T).Name} is not in the PanelRegistry assigned to UIRoot.");
            }
            var instance = Object.Instantiate(prefab, _parent);
            instance.Attach(this);
            instance.HideImmediate();
            UiSounds.Attach(instance.gameObject);
            _instances[typeof(T)] = instance;
            return instance;
        }
    }
}

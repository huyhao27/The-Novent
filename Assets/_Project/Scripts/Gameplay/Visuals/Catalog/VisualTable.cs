using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.Visuals
{
    /// <summary>The lookup order of the catalog, kept apart from the asset so it can be tested.</summary>
    public sealed class VisualTable : IVisualCatalog
    {
        private readonly Dictionary<(string, string), VisualEntry> _overrides = new();
        private readonly Dictionary<(string, string), VisualEntry> _generated = new();

        public void AddGenerated(string id, string state, VisualEntry entry)
        {
            _generated[(id, state)] = entry;
        }

        public void AddOverride(string id, string state, VisualEntry entry)
        {
            _overrides[(id, state ?? string.Empty)] = entry;
        }

        public bool TryGet(string id, string state, out VisualEntry entry)
        {
            if (string.IsNullOrEmpty(id))
            {
                entry = null;
                return false;
            }
            state = string.IsNullOrEmpty(state) ? VisualStates.Default : state;
            return _overrides.TryGetValue((id, state), out entry)
                || _overrides.TryGetValue((id, string.Empty), out entry)
                || _generated.TryGetValue((id, state), out entry)
                || _generated.TryGetValue((id, VisualStates.Default), out entry);
        }
    }
}

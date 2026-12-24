using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Content
{
    public sealed class ContentTable<T> : IContentTable<T> where T : class
    {
        private readonly string _name;
        private readonly List<T> _all = new();
        private readonly Dictionary<string, T> _byId = new();

        public ContentTable(string name)
        {
            _name = name;
        }

        public IReadOnlyList<T> All => _all;

        public void Add(string id, T definition)
        {
            if (_byId.ContainsKey(id))
            {
                throw new InvalidOperationException($"Table '{_name}' has id '{id}' twice.");
            }
            _byId.Add(id, definition);
            _all.Add(definition);
        }

        public T Get(string id)
        {
            if (TryGet(id, out var definition))
            {
                return definition;
            }
            throw new KeyNotFoundException($"Table '{_name}' has no '{id}'.");
        }

        public bool TryGet(string id, out T definition)
        {
            if (id == null)
            {
                definition = null;
                return false;
            }
            return _byId.TryGetValue(id, out definition);
        }
    }
}

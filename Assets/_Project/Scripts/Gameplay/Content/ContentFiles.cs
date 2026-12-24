using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Content
{
    public sealed class ContentFiles : IContentFiles
    {
        private readonly IReadOnlyDictionary<string, string> _maps;

        public ContentFiles(IReadOnlyDictionary<string, string> maps)
        {
            _maps = maps ?? throw new ArgumentNullException(nameof(maps));
        }

        public string Map(string name)
        {
            if (_maps.TryGetValue(name, out var json))
            {
                return json;
            }
            throw new KeyNotFoundException($"No map file '{name}' in the content library.");
        }
    }
}

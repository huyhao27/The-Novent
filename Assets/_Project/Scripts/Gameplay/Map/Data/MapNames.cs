using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>Shown names and one-line notes of places, by the name the design uses for them.</summary>
    internal sealed class MapNames
    {
        private readonly Dictionary<string, (string Name, string Note)> _byDesignName = new();

        public MapNames(JsonNode root)
        {
            foreach (JsonNode row in root.Items())
            {
                string designName = row["ten"].Text();
                string name = row["ten_en"].Text();
                // Places that only have an English name are looked up by it.
                _byDesignName[designName.Length > 0 ? designName : name] = (name, row["mo_ta"].Text());
            }
        }

        public (string Name, string Note) Of(string designName)
        {
            return _byDesignName.TryGetValue(designName, out (string, string) found) ? found : (designName, null);
        }
    }
}

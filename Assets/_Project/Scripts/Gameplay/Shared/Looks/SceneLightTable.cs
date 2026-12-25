using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>Light of every place, by the id of SceneLight.csv: station rooms, Cinder rooms, zones of the belt.</summary>
    public sealed class SceneLightTable
    {
        private readonly Dictionary<string, SceneLightDef> _byId = new();
        private readonly List<SceneLightDef> _all = new();

        public SceneLightTable(IContentDatabase content)
        {
            var flickers = new Dictionary<string, LightFlickerDef>();
            foreach (var row in content.Rows("LightFlicker"))
            {
                flickers[row.Id] = new LightFlickerDef(row);
            }

            var sources = new Dictionary<string, List<LightSourceDef>>();
            foreach (var row in content.Rows("LightSource"))
            {
                var scene = row.Text("SceneLightID");
                if (!sources.TryGetValue(scene, out var list))
                {
                    sources[scene] = list = new List<LightSourceDef>();
                }

                flickers.TryGetValue(row.Text("FlickerKind"), out var flicker);
                list.Add(new LightSourceDef(row, flicker ?? LightFlickerDef.Steady));
            }

            foreach (var row in content.Rows("SceneLight"))
            {
                var isLit = sources.TryGetValue(row.Id, out var list);
                var scene = new SceneLightDef(row, isLit ? list : Array.Empty<LightSourceDef>());
                _all.Add(scene);
                _byId[scene.Id] = scene;
            }
        }

        public IReadOnlyList<SceneLightDef> All => _all;

        public bool TryGet(string id, out SceneLightDef scene)
        {
            return _byId.TryGetValue(id, out scene);
        }
    }
}

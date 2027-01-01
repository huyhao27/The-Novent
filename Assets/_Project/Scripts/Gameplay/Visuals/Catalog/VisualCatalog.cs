using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// The art of the game by id. Generated rows are rewritten by Novent/Art/Rebuild Visual Catalog;
    /// overrides are edited by hand, survive rebuilds and always win.
    /// </summary>
    [CreateAssetMenu(fileName = "VisualCatalog", menuName = "Novent/Visual Catalog")]
    public sealed class VisualCatalog : ScriptableObject, IVisualCatalog
    {
        public const string ResourcesPath = "VisualCatalog";

        [SerializeField] private List<VisualRow> _overrides = new();
        [SerializeField] private List<VisualRow> _generated = new();

        // Referenced here so that builds include them.
        [SerializeField] private Shader _cutoutShader;
        [SerializeField] private Shader _solidShader;
        [SerializeField] private Shader _toonShader;
        [SerializeField] private Shader _decalShader;
        [SerializeField] private Shader _driftlifeCompositor;

        private VisualTable _table;

        public Shader CutoutShader => _cutoutShader;

        public Shader SolidShader => _solidShader;

        public Shader ToonShader => _toonShader;

        public Shader DecalShader => _decalShader;

        public Shader DriftlifeCompositor => _driftlifeCompositor;

        public bool TryGet(string id, string state, out VisualEntry entry)
        {
            if (_table == null)
            {
                BuildTable();
            }
            return _table.TryGet(id, state, out entry);
        }

        /// <summary>For the Editor builder.</summary>
        public void SetGenerated(List<VisualRow> rows, Shader cutout, Shader solid, Shader toon, Shader decal,
            Shader driftlifeCompositor = null)
        {
            _generated = rows;
            _cutoutShader = cutout;
            _solidShader = solid;
            _toonShader = toon;
            _decalShader = decal;
            _driftlifeCompositor = driftlifeCompositor;
            _table = null;
        }

        /// <summary>For Editor tools: draws an id from a prefab by hand override; null takes the override away.</summary>
        public void SetPrefabOverride(string id, GameObject prefab)
        {
            _overrides.RemoveAll(row => row.Id == id && row.State == VisualStates.Default);
            if (prefab != null)
            {
                _overrides.Add(new VisualRow { Id = id, State = VisualStates.Default, Entry = { Prefab = prefab } });
            }
            _table = null;
        }

        private void OnValidate()
        {
            _table = null;
        }

        private void BuildTable()
        {
            _table = new VisualTable();
            foreach (var row in _generated)
            {
                _table.AddGenerated(row.Id, row.State, row.Entry);
            }
            foreach (var row in _overrides)
            {
                // A half-filled line must not blank out the art it was meant to replace.
                if (row.Entry.Prefab != null || row.Entry.Sprite != null || row.Entry.TopTexture != null)
                {
                    _table.AddOverride(row.Id, row.State, row.Entry);
                }
            }
        }
    }
}

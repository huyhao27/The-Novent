using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Visuals.Creatures;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Materials and meshes shared by all views; destroyed with the module.</summary>
    public sealed class VisualAssets : IDisposable
    {
        // Shipped with the painted places, which hold materials of it.
        private const string BlendShader = "Novent/Painting";

        private static readonly int s_mainTex = Shader.PropertyToID("_MainTex");

        private readonly Dictionary<Texture, Material> _cutouts = new();
        private readonly Dictionary<Texture, Material> _solids = new();
        private readonly Dictionary<(Sprite, bool, bool), Mesh> _billboards = new();
        private readonly Dictionary<(Sprite, int, bool), Mesh> _cells = new();
        private readonly Dictionary<Texture, Material> _blends = new();
        private readonly Dictionary<VisualEntry, DriftlifeRig> _rigs = new();
        private readonly List<Object> _owned = new();
        private readonly Shader _cutoutShader;
        private readonly Shader _solidShader;
        private readonly Shader _toonShader;
        private readonly Shader _decalShader;
        private Shader _blendShader;
        private Material _toon;
        private Material _decal;
        private readonly Shader _driftlifeCompositor;
        private Material _driftlifeMaterial;

        public VisualAssets(VisualCatalog catalog, VisualsSettings settings)
        {
            Settings = settings;
            // Shader.Find only works in the Editor or for included shaders, so the catalog's win.
            _cutoutShader = Pick(catalog != null ? catalog.CutoutShader : null, "Novent/Billboard Cutout");
            _solidShader = Pick(catalog != null ? catalog.SolidShader : null, "Novent/Solid Block");
            _toonShader = Pick(catalog != null ? catalog.ToonShader : null, "Novent/Vertex Toon");
            _decalShader = Pick(catalog != null ? catalog.DecalShader : null, "Novent/Shape Decal");
            _driftlifeCompositor = catalog != null ? catalog.DriftlifeCompositor : null;
        }

        public VisualsSettings Settings { get; }

        internal DriftlifeRig RigFor(VisualEntry entry)
        {
            if (_driftlifeCompositor == null || !_driftlifeCompositor.isSupported || entry.JointData == null ||
                entry.JointAtlas == null || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))
            {
                return null;
            }
            if (!_rigs.TryGetValue(entry, out var rig))
            {
                if (!DriftlifeRig.TryRead(entry.JointData.text, out rig) || !rig.Fits(entry.JointAtlas) ||
                    (!string.IsNullOrEmpty(rig.OutlinePath) && !rig.Fits(entry.JointOutline)))
                {
                    rig = null;
                }
                _rigs.Add(entry, rig);
            }
            return rig;
        }

        internal DriftlifePicture CreateJointPicture(DriftlifeRig rig, VisualEntry entry)
        {
            if (_driftlifeMaterial == null)
            {
                _driftlifeMaterial = Own(new Material(_driftlifeCompositor));
            }
            return new DriftlifePicture(rig, entry.JointAtlas, entry.JointOutline, _driftlifeMaterial);
        }

        public Material Toon => _toon != null ? _toon : _toon = Own(new Material(_toonShader));

        public Material Decal => _decal != null ? _decal : _decal = Own(new Material(_decalShader));

        public Material Cutout(Texture texture)
        {
            return Cached(_cutouts, _cutoutShader, texture);
        }

        public Material Solid(Texture texture)
        {
            return Cached(_solids, _solidShader, texture);
        }

        public Mesh Billboard(Sprite sprite, bool isFlat, bool isFlipped)
        {
            var key = (sprite, isFlat, isFlipped);
            if (_billboards.TryGetValue(key, out var mesh))
            {
                return mesh;
            }
            var texture = sprite.texture;
            var area = sprite.textureRect;
            var uv = new Rect(area.x / texture.width, area.y / texture.height,
                area.width / texture.width, area.height / texture.height);
            var data = new MeshData();
            BillboardMeshMath.Build(data, sprite.rect.size, sprite.pivot, sprite.pixelsPerUnit, uv, isFlat, isFlipped);
            mesh = Own(new Mesh { name = sprite.name });
            data.CopyTo(mesh);
            _billboards[key] = mesh;
            return mesh;
        }

        /// <summary>For art that lets the background through. Falls back to the hard edge when the shader is not there.</summary>
        public Material Blend(Texture texture)
        {
            _blendShader = _blendShader != null ? _blendShader : Shader.Find(BlendShader);
            return _blendShader != null ? Cached(_blends, _blendShader, texture) : Cutout(texture);
        }

        /// <summary>One cell of a sheet. A sheet is always cut by the same grid.</summary>
        public Mesh Cell(Sprite sheet, SheetGrid grid, int column, int row, bool isFlipped)
        {
            var key = (sheet, row * grid.Columns + column, isFlipped);
            if (_cells.TryGetValue(key, out var mesh))
            {
                return mesh;
            }

            var texture = sheet.texture;
            var area = grid.AreaOf(sheet.rect, column, row);
            var uv = new Rect(area.x / texture.width, area.y / texture.height,
                area.width / texture.width, area.height / texture.height);
            var data = new MeshData();
            BillboardMeshMath.Build(data, grid.CellSize, Vector2.Scale(grid.CellSize, grid.Pivot), 1f, uv, false, isFlipped);
            mesh = Own(new Mesh { name = sheet.name });
            data.CopyTo(mesh);
            _cells[key] = mesh;
            return mesh;
        }

        public T Own<T>(T asset) where T : Object
        {
            _owned.Add(asset);
            return asset;
        }

        public void Dispose()
        {
            foreach (var asset in _owned)
            {
                Destroy(asset);
            }
            _owned.Clear();
            _cutouts.Clear();
            _solids.Clear();
            _billboards.Clear();
            _cells.Clear();
            _rigs.Clear();
            _driftlifeMaterial = null;
            _blends.Clear();
            _toon = null;
            _decal = null;
        }

        public static void Destroy(Object target)
        {
            if (target == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }

        /// <summary>A child object that draws a mesh without shadows.</summary>
        public static MeshRenderer CreateRenderer(string name, Transform parent, out MeshFilter filter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static Shader Pick(Shader assigned, string name)
        {
            if (assigned != null)
            {
                return assigned;
            }
            var found = Shader.Find(name);
            if (found == null)
            {
                throw new InvalidOperationException(
                    $"Shader '{name}' is missing. Run Novent/Art/Rebuild Visual Catalog.");
            }
            return found;
        }

        private Material Cached(Dictionary<Texture, Material> cache, Shader shader, Texture texture)
        {
            if (texture == null)
            {
                texture = Texture2D.whiteTexture;
            }
            if (!cache.TryGetValue(texture, out var material))
            {
                material = Own(new Material(shader) { name = texture.name });
                material.SetTexture(s_mainTex, texture);
                cache[texture] = material;
            }
            return material;
        }
    }
}

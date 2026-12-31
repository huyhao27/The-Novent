using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.Visuals
{
    public sealed class VisualFactory : IVisualFactory, IDisposable
    {
        private readonly IVisualCatalog _catalog;
        private readonly BlockMeshBuilder _blocks;

        public VisualFactory(IVisualCatalog catalog, VisualAssets assets)
        {
            _catalog = catalog;
            Assets = assets;
            _blocks = new BlockMeshBuilder(catalog, assets);
        }

        public VisualAssets Assets { get; }

        public bool HasPicture(string id)
        {
            return _catalog.TryGet(id, VisualStates.Default, out var entry) && entry.Sprite != null;
        }

        public ISpriteView CreateSprite(Transform parent)
        {
            var view = Create<SpriteStateView>("Sprite", parent);
            view.Bind(_catalog, Assets);
            return view;
        }

        public ISheetView CreateSheet(Transform parent)
        {
            var view = Create<SheetView>("Sheet", parent);
            view.Setup(_catalog, Assets);
            return view;
        }

        public IShapeDecal CreateDecal(Transform parent)
        {
            var decal = Create<ShapeDecal>("Decal", parent);
            decal.Bind(Assets);
            return decal;
        }

        public ICharacterVisual CreateCharacter(Transform parent, string characterId, Color accent)
        {
            if (_catalog.TryGet(characterId, VisualStates.Default, out var entry) && entry.Prefab != null)
            {
                var instance = Object.Instantiate(entry.Prefab, parent);
                if (instance.TryGetComponent<ICharacterVisual>(out var model))
                {
                    return model;
                }
                Debug.LogError($"Prefab override of '{characterId}' has no ICharacterVisual component.", entry.Prefab);
                VisualAssets.Destroy(instance);
            }
            if (CharacterSheets.TryCreate(this, parent, characterId, out var figure))
            {
                return figure;
            }

            var rig = Create<CharacterRig>("Character", parent);
            var tool = CreateSprite(rig.transform);
            rig.Build(Assets, tool, CharacterRoster.IndexOf(characterId) >= 2 ? CharacterRoster.AccentOf(characterId) : accent);
            return rig;
        }

        public GameObject CreateSolids(IReadOnlyList<MapSolid> solids, Transform parent)
        {
            return _blocks.Build(solids, parent);
        }

        public GameObject CreateSolid(MapSolid solid, Transform parent)
        {
            return _blocks.BuildOne(solid, parent);
        }

        public void Dispose()
        {
            Assets.Dispose();
        }

        private static T Create<T>(string name, Transform parent) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }
    }
}

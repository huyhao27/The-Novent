using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Core.Modules
{
    /// <summary>
    /// Which gameplay modules the game installs: tick or untick in the Inspector, no code change.
    /// The asset lives at Resources/ModuleCatalog. In the Editor every IGameModule class in the
    /// project is added automatically (enabled), so a new module only needs its class.
    /// </summary>
    [CreateAssetMenu(fileName = "ModuleCatalog", menuName = "Novent/Module Catalog")]
    public sealed class ModuleCatalog : ScriptableObject
    {
        public const string ResourcesPath = "ModuleCatalog";

        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private bool _isEnabled = true;
            [SerializeReference] private IGameModule _module;

            public Entry(IGameModule module, bool isEnabled)
            {
                _module = module;
                _isEnabled = isEnabled;
            }

            public bool IsEnabled
            {
                get => _isEnabled;
                set => _isEnabled = value;
            }

            public IGameModule Module => _module;
        }

        [SerializeField] private List<Entry> _entries = new();

        public IEnumerable<IGameModule> EnabledModules()
        {
            foreach (var entry in _entries)
            {
                if (entry.IsEnabled && entry.Module != null)
                {
                    yield return entry.Module;
                }
            }
        }

        /// <summary>Adds a module instance unless one of the same type is already listed.</summary>
        public void Add(IGameModule module, bool isEnabled = true)
        {
            if (module == null)
            {
                throw new ArgumentNullException(nameof(module));
            }
            if (!Contains(module.GetType()))
            {
                _entries.Add(new Entry(module, isEnabled));
            }
        }

        public void SetEnabled(Type moduleType, bool isEnabled)
        {
            foreach (var entry in _entries)
            {
                if (entry.Module != null && entry.Module.GetType() == moduleType)
                {
                    entry.IsEnabled = isEnabled;
                }
            }
        }

        private bool Contains(Type moduleType)
        {
            foreach (var entry in _entries)
            {
                if (entry.Module != null && entry.Module.GetType() == moduleType)
                {
                    return true;
                }
            }
            return false;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Lists every module class in the project and drops entries whose class was deleted.
        /// Editor only: builds read the saved list, so save the asset after a sync adds a module.
        /// </summary>
        public void SyncWithCode()
        {
            var hasChanged = _entries.RemoveAll(entry => entry == null || entry.Module == null) > 0;
            foreach (var type in UnityEditor.TypeCache.GetTypesDerivedFrom<IGameModule>())
            {
                // Test assemblies define throwaway modules; they must never reach a build.
                if (type.IsAbstract || type.IsGenericType || Contains(type)
                    || type.Assembly.GetName().Name.Contains(".Tests"))
                {
                    continue;
                }
                if (!type.IsSerializable || type.GetConstructor(Type.EmptyTypes) == null)
                {
                    Debug.LogWarning(
                        $"{type.Name} implements IGameModule but needs [Serializable] and a parameterless " +
                        "constructor to appear in the ModuleCatalog.", this);
                    continue;
                }
                _entries.Add(new Entry((IGameModule)Activator.CreateInstance(type), true));
                hasChanged = true;
            }
            if (hasChanged)
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }

        private void OnValidate()
        {
            SyncWithCode();
        }
#endif
    }
}

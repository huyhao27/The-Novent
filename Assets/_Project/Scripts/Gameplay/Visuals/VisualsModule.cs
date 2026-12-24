using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Registers IVisualCatalog and IVisualFactory. Without a catalog every id is a gray box.</summary>
    [Serializable]
    public sealed class VisualsModule : IGameModule
    {
        [Tooltip("Empty = Resources/VisualCatalog.")]
        [SerializeField] private VisualCatalog _catalog;
        [SerializeField] private VisualsConfig _config;

        private static readonly Type[] s_required = Array.Empty<Type>();

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var catalog = _catalog != null ? _catalog : Resources.Load<VisualCatalog>(VisualCatalog.ResourcesPath);
            var settings = _config != null ? _config.Settings : new VisualsSettings();
            IVisualCatalog lookup = catalog != null ? catalog : new VisualTable();
            Services.Register(lookup);
            Services.Register<IVisualFactory>(new VisualFactory(lookup, new VisualAssets(catalog, settings)));
        }

        public void Uninstall()
        {
            if (Services.TryGet<IVisualFactory>(out var factory))
            {
                (factory as IDisposable)?.Dispose();
            }
            Services.Unregister<IVisualFactory>();
            Services.Unregister<IVisualCatalog>();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Novent.Core.Modules
{
    /// <summary>
    /// Installs enabled modules once their required services are registered, in whatever order
    /// that allows, and uninstalls them in reverse. Registered as a service by GameBootstrap;
    /// disposing it (Services.Reset) uninstalls everything.
    /// </summary>
    public sealed class ModuleInstaller : IDisposable
    {
        private readonly List<IGameModule> _installed = new();

        public IReadOnlyList<IGameModule> Installed => _installed;

        public bool IsInstalled<TModule>() where TModule : IGameModule
        {
            for (var i = 0; i < _installed.Count; i++)
            {
                if (_installed[i] is TModule)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Installs every module whose requirements can be met, including services that other
        /// modules in the same call register. After installing the rest, throws naming each module
        /// left out and the services it lacks.
        /// </summary>
        public void Install(IEnumerable<IGameModule> modules)
        {
            if (modules == null)
            {
                throw new ArgumentNullException(nameof(modules));
            }

            var pending = new List<IGameModule>();
            foreach (var module in modules)
            {
                if (module == null)
                {
                    continue;
                }
                // Two instances of one module would register the same services twice.
                if (IsTypeListed(_installed, module.GetType()) || IsTypeListed(pending, module.GetType()))
                {
                    Debug.LogWarning($"Module {module.GetType().Name} is listed twice; installing it once.");
                    continue;
                }
                pending.Add(module);
            }

            // Repeat passes so a module may come before the module that registers the service it needs.
            var madeProgress = true;
            while (pending.Count > 0 && madeProgress)
            {
                madeProgress = false;
                for (var i = 0; i < pending.Count; i++)
                {
                    var module = pending[i];
                    if (!HasRequirements(module))
                    {
                        continue;
                    }
                    InstallOne(module);
                    pending.RemoveAt(i);
                    i--;
                    madeProgress = true;
                }
            }

            if (pending.Count > 0)
            {
                throw new InvalidOperationException(DescribeMissing(pending));
            }
        }

        public void UninstallAll()
        {
            for (var i = _installed.Count - 1; i >= 0; i--)
            {
                try
                {
                    _installed[i].Uninstall();
                }
                catch (Exception exception)
                {
                    // Keep going: one broken Uninstall must not leave the other modules' services behind.
                    Debug.LogException(exception);
                }
            }
            _installed.Clear();
        }

        public void Dispose()
        {
            UninstallAll();
        }

        private void InstallOne(IGameModule module)
        {
            try
            {
                module.Install();
            }
            catch (Exception exception)
            {
                // Undo whatever it registered before failing, so a retry or the next play starts clean.
                try
                {
                    module.Uninstall();
                }
                catch (Exception uninstallException)
                {
                    Debug.LogException(uninstallException);
                }
                throw new InvalidOperationException(
                    $"Module {module.GetType().Name} failed to install: {exception.Message}", exception);
            }
            _installed.Add(module);
        }

        private static bool IsTypeListed(List<IGameModule> modules, Type type)
        {
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i].GetType() == type)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasRequirements(IGameModule module)
        {
            var required = module.RequiredServices;
            if (required == null)
            {
                return true;
            }
            for (var i = 0; i < required.Count; i++)
            {
                if (!Services.IsRegistered(required[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static string DescribeMissing(List<IGameModule> pending)
        {
            var message = new StringBuilder("Some modules were not installed because a required service is missing:");
            foreach (var module in pending)
            {
                message.Append("\n- Module ").Append(module.GetType().Name).Append(" needs ");
                var isFirst = true;
                foreach (var type in module.RequiredServices)
                {
                    if (Services.IsRegistered(type))
                    {
                        continue;
                    }
                    message.Append(isFirst ? string.Empty : ", ").Append(type.Name);
                    isFirst = false;
                }
            }
            message.Append("\nEnable the module that provides it in the ModuleCatalog asset, or register it in GameBootstrap.");
            return message.ToString();
        }
    }
}

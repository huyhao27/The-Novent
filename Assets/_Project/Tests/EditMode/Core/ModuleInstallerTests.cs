using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Novent.Core;
using Novent.Core.Modules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Novent.Tests.Core
{
    public class ModuleInstallerTests
    {
        private sealed class StorageService
        {
        }

        private sealed class PickupService
        {
        }

        [Serializable]
        private sealed class StorageModule : IGameModule
        {
            public IReadOnlyList<Type> RequiredServices => Array.Empty<Type>();

            public void Install()
            {
                Services.Register(new StorageService());
            }

            public void Uninstall()
            {
                Services.Unregister<StorageService>();
            }
        }

        [Serializable]
        private sealed class PickupModule : IGameModule
        {
            public IReadOnlyList<Type> RequiredServices { get; } = new[] { typeof(StorageService) };

            public void Install()
            {
                Services.Register(new PickupService());
            }

            public void Uninstall()
            {
                Services.Unregister<PickupService>();
            }
        }

        [Serializable]
        private sealed class BrokenModule : IGameModule
        {
            public IReadOnlyList<Type> RequiredServices => null;

            public void Install()
            {
                throw new InvalidOperationException("boom");
            }

            public void Uninstall()
            {
            }
        }

        private ModuleInstaller _installer;
        private ModuleCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _installer = new ModuleInstaller();
            _catalog = ScriptableObject.CreateInstance<ModuleCatalog>();
        }

        [TearDown]
        public void TearDown()
        {
            _installer.UninstallAll();
            Object.DestroyImmediate(_catalog);
            Services.Reset();
        }

        [Test]
        public void Install_ModuleWithoutRequirements_RegistersItsService()
        {
            _installer.Install(new IGameModule[] { new StorageModule() });

            Assert.That(Services.IsRegistered(typeof(StorageService)), Is.True);
            Assert.That(_installer.IsInstalled<StorageModule>(), Is.True);
        }

        [Test]
        public void Install_MissingService_ThrowsNamingModuleAndService()
        {
            var error = Assert.Throws<InvalidOperationException>(
                () => _installer.Install(new IGameModule[] { new PickupModule() }));

            StringAssert.Contains(nameof(PickupModule), error.Message);
            StringAssert.Contains(nameof(StorageService), error.Message);
            Assert.That(_installer.IsInstalled<PickupModule>(), Is.False);
        }

        [Test]
        public void Install_MissingService_StillInstallsOtherModules()
        {
            _catalog.Add(new StorageModule(), isEnabled: false);
            _catalog.Add(new PickupModule());
            var other = new OtherModule();

            Assert.Throws<InvalidOperationException>(
                () => _installer.Install(_catalog.EnabledModules().Append(other)));

            Assert.That(_installer.Installed, Is.EqualTo(new IGameModule[] { other }));
        }

        [Test]
        public void Install_DependentListedFirst_InstallsBothInDependencyOrder()
        {
            _installer.Install(new IGameModule[] { new PickupModule(), new StorageModule() });

            Assert.That(_installer.Installed.Select(m => m.GetType()),
                Is.EqualTo(new[] { typeof(StorageModule), typeof(PickupModule) }));
        }

        [Test]
        public void Install_ModuleThrows_WrapsWithModuleName()
        {
            var error = Assert.Throws<InvalidOperationException>(
                () => _installer.Install(new IGameModule[] { new BrokenModule() }));

            StringAssert.Contains(nameof(BrokenModule), error.Message);
        }

        [Test]
        public void Install_ModuleThrowsAfterRegistering_UninstallsIt()
        {
            Assert.Throws<InvalidOperationException>(
                () => _installer.Install(new IGameModule[] { new HalfInstalledModule() }));

            Assert.That(Services.IsRegistered(typeof(StorageService)), Is.False);
        }

        [Test]
        public void Install_SameTypeTwice_InstallsOnce()
        {
            LogAssert.Expect(LogType.Warning, new Regex(nameof(StorageModule)));

            _installer.Install(new IGameModule[] { new StorageModule(), new StorageModule() });

            Assert.That(_installer.Installed, Has.Count.EqualTo(1));
        }

        [Test]
        public void Catalog_EnabledModules_ReturnsCopies()
        {
            var listed = new StorageModule();
            _catalog.Add(listed);

            Assert.That(_catalog.EnabledModules().Single(), Is.Not.SameAs(listed));
        }

        [Test]
        public void Catalog_DisabledModule_IsNotInstalled()
        {
            _catalog.Add(new StorageModule());
            _catalog.SetEnabled(typeof(StorageModule), false);

            _installer.Install(_catalog.EnabledModules());

            Assert.That(_installer.IsInstalled<StorageModule>(), Is.False);
            Assert.That(Services.IsRegistered(typeof(StorageService)), Is.False);
        }

        [Test]
        public void Catalog_AddSameTypeTwice_ListsItOnce()
        {
            _catalog.Add(new StorageModule());
            _catalog.Add(new StorageModule());

            Assert.That(_catalog.EnabledModules().Count(), Is.EqualTo(1));
        }

        [Test]
        public void UninstallAll_RemovesServicesInReverseOrder()
        {
            _installer.Install(new IGameModule[] { new StorageModule(), new PickupModule() });

            _installer.UninstallAll();

            Assert.That(Services.IsRegistered(typeof(StorageService)), Is.False);
            Assert.That(Services.IsRegistered(typeof(PickupService)), Is.False);
            Assert.That(_installer.Installed, Is.Empty);
        }

        [Test]
        public void ServicesReset_WithInstallerRegistered_UninstallsModules()
        {
            Services.Register(_installer);
            _installer.Install(new IGameModule[] { new StorageModule() });

            Assert.DoesNotThrow(Services.Reset);

            Assert.That(_installer.Installed, Is.Empty);
        }

        [Serializable]
        private sealed class HalfInstalledModule : IGameModule
        {
            public IReadOnlyList<Type> RequiredServices => Array.Empty<Type>();

            public void Install()
            {
                Services.Register(new StorageService());
                throw new InvalidOperationException("boom");
            }

            public void Uninstall()
            {
                Services.Unregister<StorageService>();
            }
        }

        [Serializable]
        private sealed class OtherModule : IGameModule
        {
            public IReadOnlyList<Type> RequiredServices => Array.Empty<Type>();

            public void Install()
            {
            }

            public void Uninstall()
            {
            }
        }
    }
}

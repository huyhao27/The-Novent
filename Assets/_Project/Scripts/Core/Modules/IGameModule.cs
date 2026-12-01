using System;
using System.Collections.Generic;

namespace Novent.Core.Modules
{
    /// <summary>
    /// A gameplay feature that can be switched on or off in the ModuleCatalog asset without code
    /// changes. Implementations are [Serializable] classes with a parameterless constructor (the
    /// catalog stores them by [SerializeReference]); their serialized fields become per-module settings.
    /// </summary>
    public interface IGameModule
    {
        /// <summary>
        /// Service types (as registered in Services) that must exist before Install runs. A missing
        /// one fails with this module's name instead of a NullReferenceException later.
        /// </summary>
        IReadOnlyList<Type> RequiredServices { get; }

        /// <summary>Registers this module's services and request handlers.</summary>
        void Install();

        /// <summary>Undoes Install: unregisters what it registered.</summary>
        void Uninstall();
    }
}

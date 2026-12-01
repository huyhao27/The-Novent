---
paths:
  - "Assets/_Project/Scripts/**"
  - "Assets/_Project/**/*.asmdef"
---

# Architecture — independent modules, contracts in Shared, one composition root

Four developers build modules in parallel and plug them together later. Each gameplay module
compiles alone against Core + Gameplay.Shared, runs alone in its Dev scene, and is joined to other
modules only in a separate "Nối" task. Inside a module the developer chooses the design; the
rules below are the borders between modules. Copy the shape of an existing sibling before inventing one.

## Modules (one asmdef each, namespace = asmdef name + subfolder)

| Folder `Assets/_Project/Scripts/` | Assembly | May reference | Holds |
|---|---|---|---|
| `Core/` | `Novent.Core` | Unity only | `Services`, `EventBus<T>`, `PoolService`, `SaveService`, `SeededRandom`, `INetSession`/`PlayerId`, `ISessionLauncher`, `IRequestChannel`, `IGameModule`/`ModuleCatalog` |
| `Gameplay/Shared/` | `Novent.Gameplay.Shared` | Core | Contracts between modules: interfaces (`IGameInput`, inventory…), ids, request structs, and `Events/` — events that cross a module border. No logic |
| `Gameplay/<Module>/` | `Novent.Gameplay.<Module>` | **Core + Gameplay.Shared only** (+ Unity packages it needs) | One feature: `Player/`, `Input/`, `Inventory/`, `Oxygen/`… rules, views, its `Dev/` test helpers |
| `UI/` (+ `UI/<Feature>/`) | `Novent.UI` (or `Novent.UI.<Feature>`) | Core, Gameplay.Shared | `Panel`, `PanelService`, `PanelRegistry`, `UIRoot`, feature panels |
| `Net/` (+ `Net/<Feature>/`) | `Novent.Net` | Core, Gameplay.Shared, netcode packages | `INetSession`/`ISessionLauncher` implementation, request forwarder, networked adapters. The only place netcode types appear |
| `Boot/` | `Novent.Boot` | everything | `GameBootstrap` — the composition root |
| `Editor/` | `Novent.Editor` (Editor only) | anything | Tools, importers (JSON → SO), cheats |

- A module **never references another module's assembly** — the compiler then enforces the
  border. Needing something from another module means a contract in `Gameplay.Shared`
  (interface + `Services.Get<IThing>()`, or an event) that the other module implements.
- Changing `Gameplay.Shared` or Core changes everyone's contract: PR reviewed by the Platform owner.
- A new module creates its asmdef from the template in the `novent-architecture` skill and is
  added to the references of `Novent.Boot` and `Novent.Tests.EditMode`.

## Installing a module

A module has one `[Serializable]` class implementing `IGameModule` (parameterless constructor):
`RequiredServices` lists what it needs, `Install` registers its services and request handlers,
`Uninstall` undoes that. `GameBootstrap` installs every module ticked in
`Assets/_Project/Resources/ModuleCatalog.asset`; new module classes appear there automatically in
the Editor. Turning a module off is an Inspector tick, not a code change. A missing required
service fails with the module's name.

## Services

- Core services are created **only** in `GameBootstrap` (runs before the first scene, every Play);
  module services in their module's `Install`; scene-owned ones by their scene root (`UIRoot`
  registers `PanelService` and unregisters on destroy).
- Read with `Services.Get<T>()` in `Awake`/`Start`/constructor and cache it; never in field
  initializers, never per frame. A missing service throws a named error — fix the registration.
- A service is a plain C# class. An interface only where another module reads it through
  `Gameplay.Shared`, two implementations exist, or a test needs a fake.
- No new singleton `MonoBehaviour` managers and no `FindAnyObjectByType` to reach systems.

## Communication

| Need | Use |
|---|---|
| Something happened that another module reacts to | `EventBus<TEvent>.Publish(...)`; `readonly struct …Event` in `Gameplay/Shared/Events/` (one file per event) |
| Something happened that only this module's own UI/audio hears | Event beside the publisher, inside the module |
| A module needs data or an action from another | Interface in `Gameplay.Shared`, implemented by the owner, read via `Services.Get<IThing>()` |
| Player/UI changes shared state | `Services.Get<IRequestChannel>().Send(new XxxRequest{…})` → host handler validates → applies (see `coop.md`) |
| Inspector wiring inside one prefab | `[SerializeField]` reference |

The event bus is local to one machine — never treat it as network sync. Subscribe in `OnEnable`,
unsubscribe in `OnDisable`.

## Building a module alone, joining later

1. The module task: own asmdef, own Dev scene `Assets/_Project/Scenes/Dev/<Module>_Test.unity`
   that runs it without any other module (fakes for the Shared interfaces it reads), EditMode
   tests for its logic. It publishes and listens to Shared events but nobody else is wired yet.
2. The "Nối" task (separate, after both sides exist): ticks the modules in the catalog, wires
   prefabs/scenes, adds any missing Shared event, and checks the flow in the real scene + MPPM.

## Data

- Design numbers: one ScriptableObject per feature (`OxygenConfig`, `DriftlifeDef`) under
  `Assets/_Project/Configs/`, imported from the GDD data when available. SOs are read-only at
  runtime; runtime state lives in plain C# objects.
- Saved state: a `[Serializable]` `<Feature>SaveData` class written through `SaveService` with a
  stable key. World slot belongs to the host; each player keeps a profile slot. Changing a saved
  shape → bump `SaveService.CurrentVersion` and add a migration step.
- The world seed is saved with the world; the session for that world is created from it, never
  from a fresh `TickCount`, so a reloaded world regenerates the same map and loot.
- IDs designers edit are strings; enums stored as ints are append-only.

## Pools and spawning

`PoolService` is for local cosmetics (VFX, damage numbers, debris). Networked objects are
spawned by the host through the netcode library.

## Scenes

`Assets/_Project/Scenes/`: `MainMenu`, `Station`, `Expedition` (+ module test scenes under
`Scenes/Dev/`). Shared scenes hold prefab instances, not hand-built hierarchies. Every scene must
work when played directly — `GameBootstrap` runs before any scene, so services are always there.

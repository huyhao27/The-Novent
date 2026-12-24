---
paths:
  - "Assets/_Project/Scripts/**"
  - "Assets/_Project/**/*.asmdef"
---

# Architecture — modules, services, one-way dependencies

Four developers work in parallel; netcode is Netcode for GameObjects (listen-host). The structure
keeps each feature in its own assembly, gameplay rules in plain C# (testable, netcode-free), and
shared services created in known places. Copy the shape of an existing sibling before inventing one.

## Modules (one asmdef each, namespace = asmdef name + subfolder)

| Folder `Assets/_Project/Scripts/` | Assembly | May reference | Holds |
|---|---|---|---|
| `Core/` | `Novent.Core` | Unity only | `Services`, `EventBus<T>`, `PoolService`, `SaveService`, `SeededRandom`, `INetSession`/`OfflineSession`, `PlayerId`, `IRequestChannel`, `IGameModule`/`ModuleCatalog` |
| `Gameplay/Shared/` | `Novent.Gameplay.Shared` | Core | Contracts between features: interfaces, request structs, events |
| `Gameplay/<Feature>/` | `Novent.Gameplay.<Feature>` | Core, Gameplay.Shared | Feature rules, its module, MonoBehaviour views: `Player/`, `Inventory/`, `DayCycle/`, `Worlds/`… |
| `UI/` (+ `UI/<Feature>/`) | `Novent.UI` | Core, Gameplay.Shared | `Panel`, `PanelService`, `PanelRegistry`, `UIRoot`, feature panels |
| `Net/` (+ `Net/<Feature>/`) | `Novent.Net` | Core, Gameplay.Shared, netcode packages | `INetSession` implementation, networked adapters. The only place netcode types appear |
| `DevTools/` | `Novent.DevTools` | Core, Gameplay.Shared | Developer cheats and overlay |
| `Boot/` | `Novent.Boot` | Core, UI, Net | `GameBootstrap` — the composition root |
| `Editor/` | `Novent.Editor` (Editor only) | anything | Tools, importers (Sheet → SO), cheats |

Dependencies point down the table and never back: Core knows nothing of Gameplay, Gameplay knows
nothing of UI or Net. A feature never references another feature; what they share goes in
`Gameplay/Shared/`. Boot references no feature (`ModuleCatalog` finds them). A new feature brings
its own asmdef (template in the `novent-architecture` skill), added to `Novent.Tests.EditMode`.

## Services

- Core services are registered in `GameBootstrap` (runs before the first scene, every Play).
  A feature registers its own in `<Feature>Module : IGameModule` (`Install`/`Uninstall`), which
  the Editor adds to `Resources/ModuleCatalog`. Scene-owned ones register themselves and
  unregister on destroy (`UIRoot` → `PanelService`, `GameInputRoot` → `IGameInput`).
- Read with `Services.Get<T>()` in `Awake`/`Start`/constructor and cache it; never in field
  initializers, never per frame. A missing service throws a named error — fix the registration.
  Exception: do not cache `INetSession` in anything that outlives a session. Hosting, joining and
  leaving replace it, so a feature service takes a `Func<INetSession>` (see `DayCycleModule`).
- A service is a plain C# class. An interface only where two implementations exist, a test
  needs a fake (`ISaveStore`, `INetSession`) or another assembly uses it (`IDayCycle`).
- No new singleton `MonoBehaviour` managers and no `FindAnyObjectByType` to reach systems.

## Communication

| Need | Use |
|---|---|
| A system asks another to do something | Direct call on the service/component it holds a reference to |
| Many listeners react to something that happened (UI, audio, story flags) | `EventBus<TEvent>.Publish(new XxxEvent(...))`; one `readonly struct` per file in `Gameplay/Shared/Events/` |
| Inspector wiring inside one prefab | `[SerializeField]` reference |
| Player/UI changes shared state | `IRequestChannel.Send(new XxxRequest { … })` → the registered handler validates and applies on the host (see `coop.md`) |

The event bus is local to one machine — never treat it as network sync. Subscribe in `OnEnable`,
unsubscribe in `OnDisable`.

## Data

- Design numbers: one ScriptableObject per feature (`OxygenConfig`, `DriftlifeDef`) under
  `Assets/_Project/Configs/`, imported from the GDD Sheet when available. SOs are read-only at
  runtime; runtime state lives in plain C# objects.
- Saved state: a `[Serializable]` `<Feature>SaveData` class written through `SaveService` with a
  stable key. World slot belongs to the host; each player keeps a profile slot. Changing a saved
  shape → bump `SaveService.CurrentVersion` and add a migration step.
- World state: a feature `Set`s its section on `WorldSavingEvent` and `TryGet`s it on
  `WorldOpenedEvent`; only `IWorldLibrary.SaveCurrent()` on the host writes the file.
- The world seed is saved with the world; the session for that world is created from it, never
  from a fresh `TickCount`, so a reloaded world regenerates the same map and loot.
- IDs designers edit are strings; enums stored as ints are append-only.

## Pools and spawning

`PoolService` is for local cosmetics (VFX, damage numbers, debris). Networked objects are
spawned by the host through the netcode library.

## Scenes

`Assets/_Project/Scenes/`: `MainMenu`, `Station`, `Expedition` (+ test scenes under `Scenes/Dev/`).
Shared scenes hold prefab instances, not hand-built hierarchies. Every scene must work when
played directly — `GameBootstrap` runs before any scene, so services are always there.

---
name: novent-architecture
description: Places new code in The Novent's module structure and reuses its Core services — Services/GameBootstrap, EventBus, PoolService, SaveService, SeededRandom, INetSession, Panel/PanelService/UIRoot — when adding a feature folder, service, UI screen or popup, event, config ScriptableObject, saved data or asmdef. Load before creating a new class or folder under Assets/_Project/Scripts, and on "thêm hệ thống", "tạo module", "làm màn hình UI", "thêm popup", "lưu dữ liệu", "thêm service", "kiến trúc", "asmdef". Use it whenever a new type or folder is about to be created.
---

# Put new code where the structure expects it

The structure exists so four people can add features without touching each other's files and
so netcode types stay in one module. Reuse a Core service before writing a manager; copy a sibling
feature's shape before inventing one. The invariants are in `.claude/rules/architecture.md`
(auto-loaded under `Assets/_Project/Scripts/`); this skill is the how-to.

Reply to the user in Vietnamese.

## When this matters

- A second "manager" for something Core already does (save, pool, events) forks the project.
- Gameplay that references UI or netcode types cannot be tested without them.
- A new asmdef with the wrong references compiles alone and breaks the next teammate's pull.

## 1. Find the slot

| Adding | Goes in | Template |
|---|---|---|
| Feature rules (Oxy, bag, station bays, trade) | `Scripts/Gameplay/<Feature>/<Feature>Model.cs` (plain C#) | references/templates.md § Feature |
| Its MonoBehaviour (input, physics, visuals) | `Scripts/Gameplay/<Feature>/<Feature>View.cs` or a clear role name (`PlayerMotor`) | § Feature |
| Tuning numbers | `Scripts/Gameplay/<Feature>/<Feature>Config.cs` (SO) + asset in `Assets/_Project/Configs/` | § Config |
| Something happened (for UI/audio/story) | `Scripts/Gameplay/Shared/Events/<Name>Event.cs`: `readonly struct`, one per file | § Event |
| A player action on shared state | `Scripts/Gameplay/Shared/<Feature>/<Name>Request.cs` | §3 below |
| Saved state | `[Serializable] <Feature>SaveData` + key const, via `SaveService` | § Save |
| Screen / popup | `Scripts/UI/<Feature>/<Name>Panel.cs : Panel` + prefab in `PanelRegistry` | § Panel |
| A service used across features | Plain class in its feature, interface in `Gameplay/Shared/`, registered by `<Feature>Module` | § Service |
| Networked sync of a feature | `Scripts/Net/<Feature>/<Feature>Net.cs` | § Net |
| Editor tool / Sheet importer | `Scripts/Editor/` (`Novent.Editor`, Editor-only) | § asmdef: Net and Editor |

First file in a new `Gameplay/<Feature>/` folder creates that feature's asmdef from the template.

## 2. Reuse check (30 seconds)

`grep -rn --include=*.cs "class .*<Noun>" Assets/_Project/Scripts` and the Core list in the rule
file. Need persistence → `SaveService`. Many short-lived objects → `PoolService`. Randomness
that decides outcomes → `Services.Get<INetSession>().WorldSeed` → `new SeededRandom(seed).Fork("<feature>")`.
Cross-feature notification → `EventBus<T>`.

## 3. Shared state goes through `IRequestChannel`

```csharp
// Gameplay/Shared/Station/RepairBayRequest.cs: public fields, never the sender
[Serializable]
public struct RepairBayRequest
{
    public string bayId;
}

// Feature service: registered on every machine, runs on the host only. Unregister in Dispose.
_requests.Register<RepairBayRequest>(HandleRepair);
private void HandleRepair(PlayerId sender, RepairBayRequest request) { /* validate, apply */ }

// UI/input on any machine
Services.Get<IRequestChannel>().Send(new RepairBayRequest { bayId = bayId });
```

Decide shared vs per-player first (`.claude/rules/coop.md`). UI never writes state.

## 4. Wire it in Unity

Compile after each new file (the `unity-mcp` skill). A new MonoBehaviour is not done until it is
on a prefab/scene object with references assigned; a new SO type is not done until its asset
exists and is assigned; a new panel is not done until its prefab is in the `PanelRegistry`.
Use MCP tools or give the user click steps — never edit YAML.

## 5. Test the model

New Model logic gets EditMode tests (the `novent-test` skill); add a new feature asmdef to the
`Novent.Tests.EditMode` references.

## Common mistakes

| Instead of | Do this |
|---|---|
| `XxxManager : MonoBehaviour` singleton with `Instance` | Plain service registered by the feature's `IGameModule`, or a component referenced by `[SerializeField]` |
| `FindAnyObjectByType<SaveService>()` | `Services.Get<SaveService>()` cached in `Awake` |
| One `GameEvents.cs` for everyone | One `<Name>Event.cs` per event in `Gameplay/Shared/Events/` (no merge conflicts) |
| Netcode attributes in `Gameplay/` | Model stays plain; sync in `Net/<Feature>/` |
| Writing runtime values into a Config SO | Copy into the Model at start; SOs are read-only |
| `UnityEngine.Random` for loot/spawn | Forked `SeededRandom` from the world seed |
| Gameplay referencing `Novent.UI` | UI listens to events / reads the interface in `Gameplay/Shared/`; dependencies point down |
| Opening a panel by `SetActive(true)` | `Services.Get<PanelService>().Open<T>()` |

## References

- `references/templates.md` — read when creating a feature, config, event, save data, panel,
  service, or a new asmdef (feature / PlayMode tests).

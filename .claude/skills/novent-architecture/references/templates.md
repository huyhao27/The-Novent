# Templates — The Novent modules

## Contents
- Feature (model + view)
- Config
- Event
- Save
- Panel
- Service
- Net
- asmdef: feature
- asmdef: Net and Editor
- asmdef: PlayMode tests

Replace `Oxygen` with the feature name. Numbers come from the GDD; cite the section once.

## Feature

`Assets/_Project/Scripts/Gameplay/Oxygen/OxygenModel.cs` — plain C#, testable:

```csharp
using System;

namespace Novent.Gameplay.Oxygen
{
    /// <summary>Oxy is both time and health (GDD CORE LOOP). Owned by its player.</summary>
    public sealed class OxygenModel
    {
        private readonly OxygenConfig _config;

        public OxygenModel(OxygenConfig config)
        {
            _config = config;
            Current = config.Capacity;
        }

        public float Current { get; private set; }

        public bool IsEmpty => Current <= 0f;

        public event Action<float> Changed;

        public void Tick(float deltaTime)
        {
            if (IsEmpty)
            {
                return;
            }
            Current = Math.Max(0f, Current - _config.DrainPerSecond * deltaTime);
            Changed?.Invoke(Current);
        }
    }
}
```

`OxygenView.cs` — the MonoBehaviour that owns the model and feeds it time:

```csharp
using UnityEngine;

namespace Novent.Gameplay.Oxygen
{
    public sealed class OxygenView : MonoBehaviour
    {
        [SerializeField] private OxygenConfig _config;

        public OxygenModel Model { get; private set; }

        private void Awake()
        {
            Model = new OxygenModel(_config);
        }

        private void Update()
        {
            Model.Tick(Time.deltaTime);
        }
    }
}
```

## Config

```csharp
using UnityEngine;

namespace Novent.Gameplay.Oxygen
{
    [CreateAssetMenu(menuName = "Novent/Config/Oxygen", fileName = "OxygenConfig")]
    public sealed class OxygenConfig : ScriptableObject
    {
        [Tooltip("Seconds of Oxy in a full tank. Placeholder until the GDD Sheet value is imported.")]
        [SerializeField, Min(1f)] private float _capacity = 120f;

        [Tooltip("Oxy lost per second while outside the station.")]
        [SerializeField, Min(0f)] private float _drainPerSecond = 1f;

        public float Capacity => _capacity;
        public float DrainPerSecond => _drainPerSecond;
    }
}
```

Create the asset with `mcp__UnityMCP__manage_asset` (or `Create > Novent > Config > Oxygen`) in
`Assets/_Project/Configs/`, then assign it.

## Event

`Assets/_Project/Scripts/Gameplay/Shared/Events/SuffocationStartedEvent.cs`, one event per file:

```csharp
using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    public readonly struct SuffocationStartedEvent
    {
        public SuffocationStartedEvent(PlayerId player)
        {
            Player = player;
        }

        public PlayerId Player { get; }
    }
}
```

Publish: `EventBus<SuffocationStartedEvent>.Publish(new SuffocationStartedEvent(player));`
Listen (UI, audio):

```csharp
private void OnEnable() => EventBus<SuffocationStartedEvent>.Subscribe(HandleSuffocation);
private void OnDisable() => EventBus<SuffocationStartedEvent>.Unsubscribe(HandleSuffocation);
```

## Save

```csharp
[Serializable]
public sealed class StationSaveData
{
    public const string Key = "station";

    public int tally;
    public List<string> repairedBays = new();
}
```

World state, in the feature service (both events are published on the host; unsubscribe both in
`Dispose`):

```csharp
EventBus<WorldSavingEvent>.Subscribe(HandleWorldSaving);
EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);

private void HandleWorldSaving(WorldSavingEvent e) => _save.Set(StationSaveData.Key, _data);

private void HandleWorldOpened(WorldOpenedEvent e) =>
    _data = _save.TryGet(StationSaveData.Key, out StationSaveData saved) ? saved : new StationSaveData();
```

The file is written by `IWorldLibrary.SaveCurrent()` on the host, which collects every section.
Call it only at a checkpoint, never per frame; `DayCycleService` already calls it after a trip,
after trading and on sleep. Profile and settings go through `LocalSaves` instead.
Field names are the save format: renaming one loses old values → bump
`SaveService.CurrentVersion` and migrate.

## Panel

```csharp
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Pause
{
    public sealed class PausePanel : Panel
    {
        [SerializeField] private Button _resumeButton;

        private void OnEnable() => _resumeButton.onClick.AddListener(HandleResume);
        private void OnDisable() => _resumeButton.onClick.RemoveListener(HandleResume);

        private void HandleResume() => Novent.Core.Services.Get<PanelService>().Close(this);
    }
}
```

Prefab: root has `RectTransform` + `CanvasGroup` + the panel script, saved under
`Assets/_Project/Prefabs/UI/`, added to the `PanelRegistry` asset. Open with
`Services.Get<PanelService>().Open<PausePanel>()`. The scene's Canvas has `UIRoot` with the registry assigned.

## Service

Plain class in its feature (`Novent.Gameplay.Trade.TradeSchedule : ITradeSchedule, IDisposable`),
the interface in `Gameplay/Shared/Trade/`, registered by the feature's module:

```csharp
using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    [Serializable]
    public sealed class TradeModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(SaveService) };

        [NonSerialized] private TradeSchedule _schedule;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _schedule = new TradeSchedule(Services.Get<SaveService>());
            Services.Register<ITradeSchedule>(_schedule);
        }

        public void Uninstall()
        {
            Services.Unregister<ITradeSchedule>();
            _schedule?.Dispose();
            _schedule = null;
        }
    }
}
```

The Editor adds the module to `Resources/ModuleCatalog`; commit that asset change.
`GameBootstrap` is for Core services only. Consumers cache it:
`_trade = Services.Get<ITradeSchedule>();` in `Awake`.

## Net

The session is already handled: `NgoSessionLauncher` swaps `INetSession`; features never do.
`Scripts/Net/<Feature>/<Feature>Net.cs` is a `NetworkBehaviour` on the world-state object the
launcher spawns. It mirrors the host's values through a `NetworkVariable` into the feature's
`ISynced<Feature>` (in `Gameplay/Shared/`): on the host it writes on the feature's change event,
on a client it calls `Restore` with the spawn snapshot and `ApplySynced` on later changes.
Requests do not go through it (`IRequestChannel` forwards them). Copy `Net/DayCycle/DayCycleNet.cs`.
Netcode types never appear outside `Scripts/Net/`.

## asmdef: feature

`Assets/_Project/Scripts/Gameplay/Oxygen/Novent.Gameplay.Oxygen.asmdef`:

```json
{
    "name": "Novent.Gameplay.Oxygen",
    "rootNamespace": "Novent.Gameplay.Oxygen",
    "references": ["Novent.Core", "Novent.Gameplay.Shared"],
    "autoReferenced": true
}
```

Add package assemblies it uses (e.g. `Unity.InputSystem`), never another feature. Then add it to
the `Novent.Tests.EditMode` references; `Novent.Boot` does not need it.

## asmdef: Net and Editor

`Novent.Net` and `Novent.Editor` already exist: add a reference to their asmdef only when new
code needs one.

## asmdef: PlayMode tests

`Assets/_Project/Tests/PlayMode/Novent.Tests.PlayMode.asmdef`: same as the EditMode one but
`"name": "Novent.Tests.PlayMode"` and `"includePlatforms": []`.

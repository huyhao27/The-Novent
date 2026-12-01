# Templates — The Novent modules

## Contents
- Module (IGameModule)
- Shared contract
- Feature (model + view)
- Config
- Event
- Save
- Panel
- Service
- Net (after netcode is chosen)
- asmdef: module, Net, Editor, PlayMode tests

Replace `Oxygen` with the feature name. Numbers come from the GDD; cite the section once.

## Module

`Assets/_Project/Scripts/Gameplay/Oxygen/OxygenModule.cs` — the module's only entry point:

```csharp
using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Oxygen;

namespace Novent.Gameplay.Oxygen
{
    [Serializable]
    public sealed class OxygenModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(IRequestChannel) };

        public IReadOnlyList<Type> RequiredServices => s_required;

        [NonSerialized] private OxygenService _service;   // runtime only; serialized fields are settings

        public void Install()
        {
            _service = new OxygenService();
            Services.Register<IOxygen>(_service);
            Services.Get<IRequestChannel>().Register<ShareOxygenRequest>(_service.HandleShareOxygen);
        }

        public void Uninstall()
        {
            Services.Get<IRequestChannel>().Unregister<ShareOxygenRequest>(_service.HandleShareOxygen);
            Services.Unregister<IOxygen>();
        }
    }
}
```

It appears in `Assets/_Project/Resources/ModuleCatalog.asset` by itself (Editor); commit the
asset change. Renaming the class later needs `[MovedFrom]`.

## Shared contract

`Assets/_Project/Scripts/Gameplay/Shared/Oxygen/IOxygen.cs` (`Novent.Gameplay.Shared.Oxygen`):
interfaces, ids and request structs only — no logic, no MonoBehaviour. The owning module
implements it; other modules read it with `Services.Get<IOxygen>()`. Changing a Shared file
needs the Platform owner's review.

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

Crossing a module border: `Assets/_Project/Scripts/Gameplay/Shared/Events/SuffocationStartedEvent.cs`
(one file per event, namespace `Novent.Gameplay.Shared.Events`; rules in the README there).
Heard only inside the module: `Assets/_Project/Scripts/Gameplay/Oxygen/OxygenEvents.cs`.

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

Write: `save.Set(StationSaveData.Key, data); save.Save();` at checkpoints (after a trip, after
trade hour, on sleep) — never per frame. Read: `save.TryGet(StationSaveData.Key, out StationSaveData data)`.
Field names are the save format: renaming one loses old values → bump
`SaveService.CurrentVersion` and migrate. World slot is written by the host only.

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

1. Plain class in the module that owns it (`Novent.Gameplay.Trade.TradeSchedule`).
2. Register it in the module's `IGameModule.Install` (list what it needs in `RequiredServices`);
   only Core services are registered in `Assets/_Project/Scripts/Boot/GameBootstrap.cs`.
3. Other modules see it only through an interface in `Gameplay.Shared`.
4. Consumers cache it: `_trade = Services.Get<ITradeSchedule>();` in `Awake`.

## Net (NGO 2.x — versions and docs in knowledge.md)

`Novent.Net` implements `ISessionLauncher` and `INetSession` and swaps the session:
`Services.Unregister<INetSession>(); Services.Register<INetSession>(session);`. Requests: on a
client it sets `RequestChannel.Forwarder`; on the host it calls `RequestChannel.DeliverBoxed(sender, request)`
— module handlers stay registered across sessions. `Scripts/Net/<Feature>/<Feature>Net.cs` is a
`NetworkBehaviour` that holds the synced values and pushes them to the module on clients.
Netcode types never appear outside `Scripts/Net/`.

## asmdef: module

`Assets/_Project/Scripts/Gameplay/Oxygen/Novent.Gameplay.Oxygen.asmdef`:

```json
{
    "name": "Novent.Gameplay.Oxygen",
    "rootNamespace": "Novent.Gameplay.Oxygen",
    "references": ["Novent.Core", "Novent.Gameplay.Shared"],
    "autoReferenced": true
}
```

Add Unity packages it needs (e.g. `Unity.InputSystem`), never another `Novent.Gameplay.<Module>`.
Then add it to `Novent.Boot` and `Novent.Tests.EditMode` references.

## asmdef: Net

```json
{
    "name": "Novent.Net",
    "rootNamespace": "Novent.Net",
    "references": ["Novent.Core", "Novent.Gameplay.Shared", "Unity.Netcode.Runtime", "Unity.Networking.Transport", "Unity.Services.Multiplayer"],
    "autoReferenced": true
}
```

Add `"Novent.Net"` to `Novent.Boot`.

## asmdef: Editor

```json
{
    "name": "Novent.Editor",
    "rootNamespace": "Novent.Editor",
    "references": ["Novent.Core", "Novent.Gameplay.Shared", "Novent.UI"],
    "includePlatforms": ["Editor"],
    "autoReferenced": false
}
```

## asmdef: PlayMode tests

`Assets/_Project/Tests/PlayMode/Novent.Tests.PlayMode.asmdef`: same as the EditMode one but
`"name": "Novent.Tests.PlayMode"` and `"includePlatforms": []`.

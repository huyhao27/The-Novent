# Gameplay/Shared/Events — events that cross a module border

Every module (`Novent.Gameplay.<Module>`) references only `Novent.Core` + `Novent.Gameplay.Shared`,
so when one module must react to something another module did, the event lives here.
Rules: `.claude/rules/architecture.md`.

## When an event goes here

| Event | Put it |
|---|---|
| Another module (or UI, audio, story) reacts to it | Here, one file per event |
| Only the publishing module's own views hear it | Inside that module, beside the publisher |

Unsure → start inside the module; move it here in the "Nối" task that first needs it.

## Shape

- `public readonly struct <Something>Event`, past tense: `ItemPickedUpEvent`, `PlayerLaunchedEvent`.
- Namespace `Novent.Gameplay.Shared.Events`, file name = type name.
- Constructor + get-only properties. Only data any module can read: `PlayerId`, string ids,
  numbers, Unity value types, enums from Shared. Never a reference to a module's class or a
  `MonoBehaviour`.
- A `<summary>` saying what happened, **on which machine it is published** (host only, the
  owner's machine, every machine) and units of any number.

```csharp
using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The host added an item to a player's bag. Published on the host.</summary>
    public readonly struct ItemPickedUpEvent
    {
        public ItemPickedUpEvent(PlayerId player, string itemId, int amount)
        {
            Player = player;
            ItemId = itemId;
            Amount = amount;
        }

        public PlayerId Player { get; }

        public string ItemId { get; }

        public int Amount { get; }
    }
}
```

Publish: `EventBus<ItemPickedUpEvent>.Publish(new ItemPickedUpEvent(player, id, 1));`
Listen: subscribe in `OnEnable`, unsubscribe in `OnDisable`.

## Not network sync

`EventBus` stays on one machine. An event published on the host is not seen by clients; clients
learn about shared state through synced state (`.claude/rules/coop.md`). Changing shared state is
a request through `IRequestChannel`, never an event.

## Changing this folder

Adding, renaming or changing an event changes every listener's contract: PR reviewed by the
Platform owner. Rename a field = update every module that reads it in the same PR.

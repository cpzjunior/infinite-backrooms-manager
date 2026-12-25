| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

The whole game follows one rule: **`Core/` does not know MonoGame**. Everything else exists to show
what happens in Core or to tell it what the player wants.

```text
Input ──ManagerCommand──▶ Core (WorkShift) ──events──▶ Scenes, Audio
                              │
                              └──read-only state──▶ Rendering
```

If you come from business applications, Core is the domain layer, scenes are the controllers and
MonoGame is the web framework: useful, replaceable and kept outside.

## Folders

| Folder | Responsibility | May depend on |
|---|---|---|
| `Core/Halls` | The endless building: addresses, rooms, doors, paths | Only .NET |
| `Core/Stock` | Objects, manual, shelves, register, orders | Only .NET |
| `Core/Entities` | Who visits and what they do | Only .NET |
| `Core/Shifts` | Rules, career catalog, progress | Only .NET |
| `Core/Simulation` | Bots that play to measure the difficulty | Only .NET |
| `Scenes/` | One class per screen; connects everything | All |
| `Rendering/` | Primitives, art, darkness, capture | Core, MonoGame |
| `Input/`, `Audio/` | Devices to commands; synthesizer | Core, MonoGame |
| `UI/`, `Localization/`, `Settings/` | Menus, texts, saved preferences | Core |

What this buys: the 83 tests never open a window, and thousands of whole shifts can be simulated to
balance the game ([chapter 4](../04-shifts-and-balance/README.md#balance-by-simulation)).

## Patterns and where to find them

| Pattern | Where | Why |
|---|---|---|
| Composition root | `BackroomsGame.LoadContent` | Services are created once, in one readable place |
| State machine | `SceneManager`, `EntityCrew` | One active screen; one activity per entity |
| Observer | `Core/Events/EventBus.cs` | The shift says "an object was stolen"; sound and banner react |
| Strategy | `IManagerController` | Keyboard, gamepad and bot are interchangeable |
| Command | `ManagerCommand` | Controllers ask; `WorkShift` decides |
| Data over code | `ShiftCatalog`, `EntityCatalog`, `StoreroomPlan` | A new variant is a new entry, not a new `if` |

### Events, in practice

```csharp
Listen<ItemStolen>(stolen =>
{
    Services.Audio.Play(SoundCue.Trouble);
    ShowBanner(Text.Format("banner.stolen", Text.Get($"side.{stolen.To}")), theme.Bad);
});
```

`EntityCrew` published the event without knowing that sound exists. Scenes subscribe in `Enter` and
dispose in `Exit`; forgetting the second half would keep dead screens reacting forever.

### One question, one answer

What does the use button do? `WorkShift.CurrentInteraction` answers with an `Interaction`: pick up,
catalog, repair, store, take, deliver, or why not. The HUD shows it as a hint, `Use()` executes it and
the bot checks it. Because all three ask the same method, the hint can never promise something the
button does not do.

### Two truths about the stock

`Inventory` keeps the **shelves** (what is there) and the **register** (what should be there) apart.
Entities change only the shelves. The audit is the difference between the two, exactly like a stock
count in a real warehouse system.

## Coordinate systems

1. **Rooms:** `RoomCoord(X, Y)`, with the storeroom at (0, 0). There is no limit in any direction.
2. **Cells:** 32 columns by 16 rows in each room. Walls and paths use them.
3. **Room pixels:** 1280x640, 40 per cell. Movement uses them.
4. **Virtual screen:** always 1280x720, with an 80-pixel HUD on top. `RoomLayout` converts.
5. **Window:** any size. `Renderer` scales the virtual screen and adds black bars.

Example: cell (3, 2) has its center at (3.5 x 40, 2.5 x 40) = (140, 100) in the room and at (140, 180)
on the virtual screen.

## Seeds instead of chance

`WorkShift` receives a seed and creates one random generator per subject: objects, manual, orders,
entities. The same seed with the same commands gives exactly the same shift, and stealing a mug does
not change which orders arrive. `A_simulated_shift_is_repeatable` depends on it.

Next: [2. Corridors and entities](../02-corridors-and-entities/README.md)

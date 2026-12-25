| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

The whole game follows one rule: **`Core/` does not know MonoGame**. Everything else exists to show
what happens in Core or to tell it what the player wants.

```text
MinigameScene ──MinigameCommand──▶ Core (MinigameShift ▶ Minigame) ──events──▶ sounds, particles
                                        │
                                        └──read-only state──▶ MinigameArt
```

If you come from business applications, Core is the domain layer, scenes are the controllers and
MonoGame is the web framework: useful, replaceable and kept outside.

## Folders

| Folder | Responsibility | May depend on |
|---|---|---|
| `Core/Shifts` | The minigames, the sequence of a shift, the career | Only .NET |
| `Core/Halls`, `Core/Stock`, `Core/Entities` | Room measures, objects, creatures | Only .NET |
| `Core/Events` | The event bus | Only .NET |
| `Scenes/` | One class per screen; connects everything | All |
| `Rendering/` | Primitives, art, darkness, capture | Core, MonoGame |
| `Input/`, `Audio/` | Keyboard and gamepad; synthesizer | Core, MonoGame |
| `UI/`, `Localization/`, `Settings/` | Menus, texts, saved preferences | Core |

What this buys: the tests never open a window, and bots play hundreds of games per second to measure the
difficulty ([chapter 4](../04-shifts-and-balance/README.md#difficulty-measured-by-bots)).

## Patterns and where to find them

| Pattern | Where | Why |
|---|---|---|
| Composition root | `BackroomsGame.LoadContent` | Services are created once, in one readable place |
| State machine | `SceneManager`, `MinigameShift`, `DemonGame` | One screen, one phase, one gaze at a time |
| Template method | `Minigame.Update` | The order never changes; each minigame only fills in the steps |
| Observer | `Core/Events/EventBus.cs` | The minigame says "hit"; sound and shake react |
| Command | `MinigameCommand` | Keyboard, gamepad and bot ask in the same way |
| Data over code | `ShiftCatalog` | A new shift is a new entry, not a new `if` |

### Events, in practice

```csharp
case MinigameMoment.StampHit:
    Services.Audio.Play(SoundCue.StampHit);
    _effects.Shake(8f);
    break;
```

The minigame published `MinigameHappened` without knowing that sound exists. The scene subscribes in `Enter` and
disposes in `Exit`; forgetting the second half would keep dead screens reacting forever.

## Coordinate systems

1. **Room pixels:** 1280x640. The rules use nothing else. The hallway is longer: 3560.
2. **Virtual screen:** always 1280x720, with an 80-pixel bar on top. `RoomLayout` converts.
3. **Window:** any size. `Renderer` scales the virtual screen and adds black bars.

Example: the point (140, 100) of the room is at (140, 180) on the virtual screen.

## Seeds instead of chance

Every minigame receives a seed. The same seed with the same commands gives exactly the same game, which is why a
test can say "with seed 5, the demon only sees what moves".

Next: [2. How the minigames work](../02-corridors-and-entities/README.md)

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
| `Input/`, `Audio/` | Keyboard, gamepad and touch; synthesizer | Core, MonoGame |
| `Platform/` | What changes between desktop, browser and Android | MonoGame |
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
| Command | `MinigameCommand` | Keyboard, gamepad, thumbs and bot ask in the same way |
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

## One game, several platforms

`Platform/IGamePlatform.cs` lists everything that changes between systems: where the saves go,
whether the game can quit, whether it runs in a window, whether a finger is the usual control.
Scenes ask it questions ("can I quit?") and never check which system they run on.

| Project | Platform class | Saves | Left out |
|---|---|---|---|
| `src/InfiniteBackroomsManager` | `DesktopPlatform` | Files | — |
| `src/InfiniteBackroomsManager.Web` | `WebPlatform` | The browser's `localStorage` | Captures, "Quit" |
| `src/InfiniteBackroomsManager.Android` | `AndroidPlatform` | Files of the app | Captures, window options |

The web and Android projects include the source files of the desktop project, instead of
referencing a library, because each one compiles against a different MonoGame package.

Touch follows the same idea: `TouchStick` turns a finger into a direction and knows nothing about the
backrooms, `TouchLayout` says where everything is for both the drawing and the input, and `TouchManager`
turns two thumbs into the same `MinigameCommand` that the keyboard gives. Three decisions matter:

- **No target to hit.** The stick is born wherever the left thumb lands and the whole right half is the
  stamp, black bars included. The eyes stay on the room.
- **Any push means full speed.** The minigames were balanced for a manager who walks or stops, and a thumb
  halfway would lose to the dark without knowing why.
- **The drawings are faint.** They almost vanish when the manager walks under them.

## Coordinate systems

1. **Room pixels:** 1280x640. The rules use nothing else. The hallway is longer: 3560.
2. **Virtual screen:** always 1280x720, with an 80-pixel bar on top. `RoomLayout` converts.
3. **Window:** any size. `Renderer` scales the virtual screen and adds black bars.

Example: the point (140, 100) of the room is at (140, 180) on the virtual screen.

## Seeds instead of chance

Every minigame receives a seed. The same seed with the same commands gives exactly the same game, which is why a
test can say "with seed 5, the demon only sees what moves".

Next: [2. How the minigames work](../02-corridors-and-entities/README.md)

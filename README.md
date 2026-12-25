| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Infinite Backrooms Manager

An absurd management game set in the Backrooms. You run the storeroom of an apparently infinite
building: find the objects that appear in the corridors, work out what is wrong with them, put them
on the right shelf, deliver the orders, and stamp DENIED on whatever comes to steal the stock.

This is a **didactic game**, built with MonoGame (C#/.NET) and the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and why it
is built this way.

## Features

- **Endless corridors:** every room is computed from its address, so you can walk in one direction
  forever and still find your way back.
- **No map:** you have signs, furniture to remember rooms by, and arrows of tape. Later on, some
  signs lie.
- **Classification:** objects breathe, drip, hum or flicker. When they do two things at once, the
  order of the manual decides, and management keeps changing it.
- **Three entities:** the Borrower steals, the Rearranger misfiles and the Gnawer damages. They act
  even while you are three rooms away.
- **Phenomena:** blackouts, corridors that move while nobody looks, and impossible copies.
- **Audit:** at the end, the shelves are compared with the register. Three stars: orders, stock
  and not a single discrepancy.
- **Ten career shifts**, each with one new idea, and a **quick shift** with your own rules.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch), three volumes, keyboard
  or gamepad, fullscreen, 4 color themes and a switch for motion effects.
- **No asset files:** art is primitive shapes; effects and menu music are synthesized in code.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Windows, Linux or macOS (MonoGame DesktopGL)

## Run

```bash
dotnet run --project src/InfiniteBackroomsManager
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and builds the
fonts.

## How to play

| | Keyboard | Gamepad |
|---|---|---|
| Walk | Arrows or WASD | Left stick or D-pad |
| Use (pick up, catalog, store, take, deliver) | E or Space | A |
| Stamp | Q | X |
| Tape an arrow to the floor | T | Y |
| Catalog form | Left/right and E, or 1 to 5; Esc closes | Left/right and A; B closes |
| Pause | Esc or P | Start |
| Fullscreen | F11 or Alt+Enter | — |
| Screenshot | F2 | — |
| Record video (needs ffmpeg) | F3 | — |

1. Leave through any door. "Last seen" on the bar shows the direction and distance, from the
   storeroom, of the last object reported.
2. You carry two objects. At the **desk** (left), write their category; the clock does not stop.
3. Put them on the **shelf** with the same icon, or hand them over at the **counter** (right) if
   somebody ordered that category.
4. When the alarm sounds, go back. A stamp or a touch makes a thief drop the object. If it got away,
   follow the packing peanuts.
5. Three expired orders and you are fired.

In Debug builds, **F9** passes the shift and **F10** gets you fired at once.

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, the "Core does not know MonoGame" rule, patterns, coordinates |
| [2. Corridors and entities](docs/02-corridors-and-entities/README.md) | Game loop, infinite worlds from a hash, the way home, state machines |
| [3. How-to recipes](docs/03-how-to/README.md) | Add a screen, text, option, shift, category, entity, sound; capture; publish |
| [4. Shifts, stars and balance](docs/04-shifts-and-balance/README.md) | Rules as data, scoring, difficulty measured by simulation |
| [5. Audio](docs/05-audio/README.md) | Sounds and music without files |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference types and
**mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` runs the tests and builds a self-contained zip per system in
`artifacts/release/<version>/` ([details](docs/03-how-to/README.md#publish-a-release)).

## Contributing and license

Contributions are welcome: see [CONTRIBUTING](CONTRIBUTING.md). The code is under the
[MIT License](LICENSE).

## Credits

Original concept: [Infinite Backrooms Manager: Entity-Proof Audit](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/infinite-backrooms-manager-entity-proof-audit),
from the [project-ideas](https://github.com/cpzjunior/project-ideas) repository. The Backrooms are
an internet legend about endless empty rooms; the entities, texts, art and sound here are original.

Fonts: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) and Anonymous Pro (Mark
Simonson), both under the SIL Open Font License (see `src/InfiniteBackroomsManager/Content/Fonts`).

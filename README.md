| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Infinite Backrooms Manager

A game of absurd minigames set in the Backrooms. You manage an apparently infinite building and you own a stamp.
Protect a living mug, outrun the dark, answer the phone without teeth, put out a fire that has opinions, and try to
survive the shift.

This is a **didactic game**, built with MonoGame (C#/.NET) and the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and why it
is built this way.

## Features

- **Ten minigames and two bosses**, each explained in one sentence. There are only two controls: walk and stamp.
- **Short shifts:** 1 to 3 minigames and a boss. Three warnings and you are fired.
- **Two bosses that take turns:** a copier that copies itself and a demon who burns whoever he sees walking.
- **A career of eight shifts**, with up to three stars in each.
- **Quick shift:** choose a minigame or let it be drawn, as hard as you like.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch), three volumes,
  fullscreen, 4 color themes and a switch for motion effects.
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
| Stamp | E or Space | A or X |
| Pause | Esc or P | Start |
| Fullscreen | F11 or Alt+Enter | — |
| Screenshot | F2 | — |
| Record video (needs ffmpeg) | F3 | — |

Keyboard and gamepad work at the same time. Before each minigame, one sentence says what to do.

| Minigame | What to do |
|---|---|
| Invasion | Do not let them take the mug |
| Hallway | Get what is at the end and outrun the dark |
| Impostor | Find and stamp the living object, 3 times |
| Blackout | What you light stands still; hold out |
| Telephone | Answer the phone without teeth |
| Chairs | Make the chairs crash into each other |
| Elevator | Stamp whoever is not human |
| Fire | Stamp the flames before they take the room |
| Maze | Find 3 green doors; the walls move |
| Endless meeting | Dodge the words until the end |
| Boss: Copier | Follow the real one and stamp it, twice |
| Boss: Demon | Steal the mug; freeze when he looks |

In Debug builds, **F9** wins the current minigame and **F10** loses it.

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, the "Core does not know MonoGame" rule, patterns, coordinates |
| [2. How the minigames work](docs/02-corridors-and-entities/README.md) | Game loop, the technique of each minigame, mazes, light |
| [3. How-to](docs/03-how-to/README.md) | Add a minigame, boss, shift, screen, text, option, sound; capture; release |
| [4. Shifts, stars and difficulty](docs/04-shifts-and-balance/README.md) | The career as data, stars, difficulty measured by bots |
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

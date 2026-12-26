| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Infinite Backrooms Manager: Entity-Proof Audit

A game of absurd minigames set in the Backrooms. You manage an apparently infinite building and you own a stamp.
Protect a living mug, outrun the dark, answer the phone without teeth, put out a fire that has opinions, and try to
survive the shift.

This is a **didactic game**, built with MonoGame (C#/.NET) and the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and why it
is built this way.

<img src="docs/media/images/menu.png" alt="Main menu: Career, Quick shift, Options and Quit" width="640">

## See it in action

Click an animation to open the full video. The videos are silent.

| Invasion (42 s) | Hallway (28 s) | Boss: Copier (20 s) |
|---|---|---|
| <a href="docs/media/videos/video-20261225-110447.mp4"><img src="docs/media/images/invasion.gif" alt="Video: The manager stamps a creature away while the mug waits" width="270"></a> | <a href="docs/media/videos/video-20261225-110643.mp4"><img src="docs/media/images/hallway.gif" alt="Video: The manager runs to the green exit with the dark right behind him" width="270"></a> | <a href="docs/media/videos/video-20261225-110531.mp4"><img src="docs/media/images/boss-copier.gif" alt="Video: The real copier bursts into paper after the stamp" width="270"></a> |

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

The desktop game only needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). The other
versions are optional:

| Version | Project | MonoGame | Install besides .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/InfiniteBackroomsManager` | DesktopGL 3.8.6.1 | Nothing |
| Browser | `src/InfiniteBackroomsManager.Web` | WebGL2 3.8.7-preview.1 (a preview) | `wasm-tools` workload |
| Android 9 or newer | `src/InfiniteBackroomsManager.Android` | Android 3.8.6.1 | `android` workload, Android SDK and a JDK |

The commands are in [Build the browser and Android versions](docs/03-how-to/README.md#build-the-browser-and-android-versions).

## Run

```bash
dotnet run --project src/InfiniteBackroomsManager
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and builds the
fonts.

## How to play

| | Keyboard | Gamepad | Touch |
|---|---|---|---|
| Walk | Arrows or WASD | Left stick or D-pad | Left thumb, anywhere on the left half |
| Stamp | E or Space | A or X | Tap anywhere on the right half |
| Pause | Esc or P | Start | Button in the corner |
| Fullscreen | F11 or Alt+Enter | — | — |
| Screenshot | F2 | — | — |
| Record video (needs ffmpeg) | F3 | — | — |

Every device works at the same time. With a finger, the manager always walks at full speed and stops when
the thumb lifts, and the menus have a directional pad, an **OK** and an **X** (back) on the screen. Before
each minigame, one sentence says what to do.

| | Minigame | What to do |
|---|---|---|
| <img src="docs/media/images/invasion.png" alt="The manager stamps a creature away while the mug waits" width="220"> | Invasion | Do not let them take the mug |
| <img src="docs/media/images/hallway.png" alt="The manager runs to the green exit with the dark right behind him" width="220"> | Hallway | Get what is at the end and outrun the dark |
| <img src="docs/media/images/impostor.png" alt="A mug with legs flees among ordinary objects" width="220"> | Impostor | Find and stamp the living object, 3 times |
| <img src="docs/media/images/blackout.png" alt="A flashlight freezes two creatures while eyes shine in the dark" width="220"> | Blackout | What you light stands still; hold out |
| <img src="docs/media/images/telephone.png" alt="Eight telephones; four ring and two show their teeth" width="220"> | Telephone | Answer the phone without teeth |
| <img src="docs/media/images/chairs.png" alt="An angry chair charges along a dashed red line" width="220"> | Chairs | Make the chairs crash into each other |
| <img src="docs/media/images/elevator.png" alt="Employees with teeth, one eye or a loose head leave the elevators" width="220"> | Elevator | Stamp whoever is not human |
| <img src="docs/media/images/fire.png" alt="Flames with faces spread over the carpet" width="220"> | Fire | Stamp the flames before they take the room |
| <img src="docs/media/images/maze.png" alt="A maze seen from above with a green door in the corner" width="220"> | Maze | Find 3 green doors; the walls move |
| <img src="docs/media/images/endless-meeting.png" alt="A speaker throws words such as DEADLINE at the manager" width="220"> | Endless meeting | Dodge the words until the end |
| <img src="docs/media/images/boss-copier.png" alt="The real copier bursts into paper after the stamp" width="220"> | Boss: Copier | Follow the real one and stamp it, twice |
| <img src="docs/media/images/boss-demon.png" alt="A furious demon sweeps the room with his burning gaze" width="220"> | Boss: Demon | Steal the mug; freeze when he looks |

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

`scripts/publish.ps1` runs the tests and builds a self-contained package per system in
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

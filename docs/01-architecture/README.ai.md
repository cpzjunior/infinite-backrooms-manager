Infinite Backrooms Manager keeps all rules in `Core/`, pure C# with System.Numerics and no MonoGame reference; Scenes, Rendering, Input, Audio, UI, Localization and Settings may depend on Core, never the reverse. Core folders: Shifts (minigames, shift sequence, career), Halls (room measures, sides), Stock (objects), Entities (creature kinds), Events.

Flow: `MinigameScene` reads keyboard and gamepad into a `MinigameCommand` (Direction, Stamp); `MinigameShift.Update(dt, command)` runs the phases Ready, Playing, Verdict, Finished and forwards the command to the current `Minigame`, which publishes `MinigameHappened(Moment, Position)` on an `EventBus`; the scene subscribes in `Enter`, disposes in `Exit`, and turns moments into sounds, particles and shake; `MinigameArt` draws read-only state (`Draw`, then `DrawOver` for what covers everybody).

Patterns: composition root in `BackroomsGame.LoadContent`; state machines (`SceneManager`, `MinigameShift`, `DemonGame`, `CopierGame`); template method (`Minigame.Update` calls `Constrain`, `Stamp`, `Advance`, `OutcomeAtTheEnd`); observer (`EventBus`); command; data catalog (`ShiftCatalog`).

Coordinates: room pixels 1280x640 (hallway 3560 long); virtual screen 1280x720 with an 80-pixel HUD (`RoomLayout`); window with letterboxing (`Renderer`). Every minigame takes a seed: same seed and commands give the same game.

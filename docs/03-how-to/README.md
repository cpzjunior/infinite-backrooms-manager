| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. How-to recipes

Step-by-step guides for the most common changes, with the files each one touches.

## Add a screen (scene)

1. Create `Scenes/MyScene.cs`, deriving from `Scene`.
2. Build a `Menu` in the constructor and receive the scene to return to.
3. Implement `Update` and `Draw`.
4. Open it: `Services.Scenes.Switch(new MyScene(Services, this));`

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

## Add a translated text

1. Add a line to the table in `scripts/generate-texts.cs`:
   `("my.key", "English", "Português", "Español", "Italiano", "Deutsch"),`.
2. Run `dotnet run scripts/generate-texts.cs` from the repository root.
3. Use `Text.Get("my.key")`, or `Text.Format("my.key", value)` for `{0}` placeholders.
4. Run `dotnet test`: it finds missing keys, different placeholders, characters outside Latin-1 and
   texts too long for their panel.

## Add a language

1. Add a column to the table and its code to `codes` in `scripts/generate-texts.cs`.
2. Register it in `Localization/LanguageCatalog.cs`.
3. For characters beyond Latin-1, add a `CharacterRegion` to the `.spritefont` files and use a font that
   has them.

## Add an option

1. Add the property to `Settings/GameSettings.cs` and fix invalid values in `Sanitize`.
2. Add a method to `Scenes/GameServices.cs` that changes, applies and saves it.
3. Add a row to `Scenes/OptionsScene.cs` and its text.

## Add a minigame

1. Add a value to `MinigameId`, before the bosses, and a line in `Minigames.Create`.
2. Create the subclass of `Minigame` in `Core/Shifts`. It only fills in four steps:
   `Constrain`, `Stamp`, `Advance` and `OutcomeAtTheEnd`.
3. Draw it in `MinigameArt` and add the case in `Draw`.
4. Add the texts `mini.<Id>`, `.help`, `.won` and `.lost`.
5. Put it in a shift of `ShiftCatalog`. The quick shift finds it by itself.
6. Run the tests. `Standing_still_never_wins` already covers the new minigame.

Good questions before starting: can it be explained in one sentence? Does it use only walking and stamping? Does the
player understand why he lost?

## Add a boss

Do the same, include it in `Minigames.Bosses` and adjust `Minigames.OtherBoss`, which today alternates between two.

## Add a shift

1. Add a value to `ShiftId` and a line to `ShiftCatalog`: the minigames and, at the end, the boss.
2. Add the texts `shift.{Id}` and `shift.{Id}.help`.

```csharp
Shift(ShiftId.NightShift, (MinigameId.Blackout, 1), (MinigameId.Maze, 1), (MinigameId.Demon, 1)),
```

The number is the difficulty: 0 or 1. A minigame that shows up for the first time must use 0; a test checks it. The
career screen fits eight rows; a ninth needs a smaller `RowHeight` in `CareerScene`.

## Add an object

Add a value to `ObjectKind` and draw it in `ObjectArt.DrawKind`. Impostor starts using it.

## Tune the difficulty

A minigame is pure C#, so a bot can play hundreds of them in a small console project:

```csharp
var game = Minigames.Create(MinigameId.Fire, level: 1, new EventBus(), seed: 7);
while (game.Outcome == MinigameOutcome.Playing)
{
    game.Update(1f / 60f, MyBot(game));
}
```

Update the table in [chapter 4](../04-shifts-and-balance/README.md#difficulty-measured-by-bots).

## Add a sound effect

1. Add a value to `SoundCue` and its recipe to the `AudioService` constructor.
2. Play it, usually in an event handler of `MinigameScene`: `Services.Audio.Play(SoundCue.MyCue);`

## Change the music

`Audio/Music/MenuTheme.cs` is the score. Change the notes, run the game and listen. `MusicTests` protect
the comfort rules ([chapter 5](../05-audio/README.md)).

## Change the icon

Edit the shapes in `scripts/make-icon.cs` and run `dotnet run scripts/make-icon.cs`. It rewrites
`Icon.ico` and `Icon.bmp`.

## Capture screenshots and video

Both work in Debug and Release builds, always at 1280x720 and without black bars.

- **F2** saves a PNG to `Pictures/Infinite Backrooms Manager/`.
- **F3** starts and stops an MP4 (H.264, 60 fps) in `Videos/Infinite Backrooms Manager/`. A blinking red
  dot shows on the window, not in the video.

Where those folders do not exist, the home folder is used. A short message confirms each capture or
explains the failure.

Recording needs [ffmpeg](https://ffmpeg.org) on the `PATH` (on Windows: `winget install Gyan.FFmpeg`,
then reopen the terminal or the IDE).

- **The video is silent:** MonoGame does not expose the mixed audio. Use
  [OBS Studio](https://obsproject.com) for a trailer with sound.
- The recorder writes one frame of video per frame drawn. On a machine that cannot keep 60 frames per
  second while recording, the video plays faster than the game did.
- Stop with F3 or close the window. The debugger's Stop button kills the game and can leave a broken
  file.

How it works (`Rendering/FrameCapture.cs`): after `Renderer.EndFrame`, the frame is still in a
`RenderTarget2D`. The screenshot saves it as PNG; the recorder copies its pixels to the standard input
of an `ffmpeg` process.

## Publish a release

`scripts/publish.ps1` builds the packages players download. It runs on PowerShell 7.4+
(Windows, Linux or macOS):

1. Change the version in **two** places: `<Version>` in `InfiniteBackroomsManager.csproj` and
   `GameInfo.Version` (shown on the menu). The script stops if they disagree.
2. Run `./scripts/publish.ps1` from the repository root. It runs the tests, publishes a
   self-contained Release build per system (players do not need .NET) and packs each one into
   `artifacts/release/<version>/`.
3. Create the `v<version>` tag (for example `v1.1.0`) on GitHub and attach the packages to the release.

The default is every desktop system MonoGame supports: Windows, Linux and macOS, each for x64
and ARM64. Choose fewer with `-Runtimes win-x64, linux-x64`. Release builds do not include the
debug keys (F9/F10). Windows packages are `.zip`; Linux and macOS ones are `.tar.gz`, which
keeps the permission to run the game. The macOS build is not notarized by Apple, so on the
first launch the player has to allow it in the system's privacy and security settings.

The script comes from the skill and finds the project, the name and the version by itself. Its
`-Web` and `-Android` switches need a project for that platform, which this game does not have
yet.

Previous: [2. How the minigames work](../02-corridors-and-entities/README.md) · Next: [4. Shifts, stars and difficulty](../04-shifts-and-balance/README.md)

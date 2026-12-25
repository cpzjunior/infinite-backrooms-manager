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

## Add a shift

1. Add a value to `ShiftId` and a `ShiftDefinition` to `ShiftCatalog`: stars to unlock and only the
   rules that differ from the default.
2. Add the texts `shift.{Id}`, `shift.{Id}.description`, `shift.{Id}.help`, `intro.{Id}` and
   `outro.{Id}`.
3. Run the tests and the [simulation](#tune-the-difficulty).

```csharp
new ShiftDefinition(ShiftId.NightShift, 17, ShiftRules.Default with
{
    CategoryCount = 4,
    Entities = new[] { EntityKind.Gnawer },
    BlackoutIntervalSeconds = 20f,
}),
```

The career screen has room for ten rows; an eleventh needs a smaller `RowHeight` in `CareerScene`.

## Change the storeroom

Edit the text map in `Core/Halls/StoreroomPlan.cs`. `K` is the desk, `C` the counter and `0` to `4` the
shelves, in the order of `Category`. Each character must form one rectangle, with a free cell in front
of it; the tests check that.

```text
"#...111111............222222...#",
"#...111111............222222...#",
"#..............................#",
"#..............................#",
"................................",
".........KKK........CCC.........",
```

## Add a category

1. Add a value to `Category`, a flag to `Symptoms` and a line to `Manual.SymptomOf`.
2. Draw a shelf for it in `StoreroomPlan` with the next digit.
3. Give it a color and an icon in `Rendering/CategoryArt.cs`, and animate the symptom in
   `Rendering/ObjectArt.cs`.
4. Add the texts `category.{Name}` and `symptom.{Name}`.
5. Raise `CategoryCount` in the shifts that use it and `QuickShiftSettings.MaxCategories`. The form fits
   five buttons; make them narrower in `CatalogForm`.

## Add an object

Add a value to `ObjectKind`, draw it in `ObjectArt.DrawKind` and add the text `object.{Name}`.

## Add an entity

1. Add a value to `EntityKind` and a profile to `EntityCatalog`.
2. Describe its deed in `EntityCrew.Work`. Walking, leaving and being stamped already work.
3. Draw it in `EntityArt` and add the text `entity.{Name}`.
4. List it in `Entities` of the shifts it should visit.

## Tune the difficulty

A shift is plain C#, so three bots can play hundreds of them:

```csharp
var rules = ShiftCatalog.Get(ShiftId.LunchBreak).Rules;
var report = BalanceSimulator.Measure(rules, BotProfile.Medium, runs: 200);
Console.WriteLine($"{report.PassRate:P0} passed, {report.AverageStars:F2} stars");
```

Run it from a test or from a small console project that references the game. The knobs, from gentle to
strong: `StockTarget`, `EntityIntervalSeconds`, `ItemRange`, `OrdersRequired`. Update the table in
[chapter 4](../04-shifts-and-balance/README.md#balance-by-simulation).

## Add a sound effect

1. Add a value to `SoundCue` and its recipe to the `AudioService` constructor.
2. Play it, usually in an event handler of `ShiftScene`: `Services.Audio.Play(SoundCue.MyCue);`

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

1. Change the version in `<Version>` (`InfiniteBackroomsManager.csproj`) and in `GameInfo.Version`.
2. Run `./scripts/publish.ps1` (PowerShell 7). It runs the tests, builds a self-contained package per
   system and prints the SHA-256 of each zip in `artifacts/release/<version>/`.
3. Create the tag on GitHub and attach the zips.

The default systems are `win-x64` and `linux-x64`; choose others with `-Runtimes win-x64, osx-arm64`.
Release builds have no debug keys. Zips made on Windows lose the Unix execute bit: Linux players run
`chmod +x InfiniteBackroomsManager` once.

Previous: [2. Corridors and entities](../02-corridors-and-entities/README.md) · Next: [4. Shifts, stars and balance](../04-shifts-and-balance/README.md)

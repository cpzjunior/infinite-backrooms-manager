using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using InfiniteBackroomsManager.Audio;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Localization;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.Scenes;
using InfiniteBackroomsManager.Settings;
using Xunit;

namespace InfiniteBackroomsManager.Tests;

public class EventBusTests
{
    private sealed record Ping(int Value);

    [Fact]
    public void Subscribers_receive_events_until_disposed()
    {
        var bus = new EventBus();
        var received = new List<int>();
        var subscription = bus.Subscribe<Ping>(ping => received.Add(ping.Value));

        bus.Publish(new Ping(1));
        subscription.Dispose();
        bus.Publish(new Ping(2));

        Assert.Equal(new[] { 1 }, received);
    }

    [Fact]
    public void Publishing_without_subscribers_is_a_no_op()
    {
        new EventBus().Publish(new Ping(1));
    }
}

public class LocalizationTests
{
    private static string LangFile(string code) => Path.Combine(AppContext.BaseDirectory, "Lang", $"{code}.json");

    private static IReadOnlyDictionary<string, string> Table(string code)
    {
        using var stream = File.OpenRead(LangFile(code));
        return Localizer.ParseTable(stream);
    }

    private static Localizer LoadLocalizer(string code) =>
        Localizer.Load(language => File.OpenRead(LangFile(language)), code);

    /// <summary>The sprite fonts contain Basic Latin and Latin-1 only (see Content/Fonts/*.spritefont).</summary>
    private static bool IsSupportedByFont(char character) =>
        character is >= ' ' and <= '~' or >= '\u00A0' and <= '\u00FF';

    [Fact]
    public void Every_language_has_exactly_the_same_keys_as_english()
    {
        var englishKeys = Table(LanguageCatalog.English.Code).Keys.OrderBy(k => k).ToArray();

        foreach (var language in LanguageCatalog.All)
        {
            Assert.Equal(englishKeys, Table(language.Code).Keys.OrderBy(k => k).ToArray());
        }
    }

    [Fact]
    public void Placeholders_match_in_every_language()
    {
        var english = Table(LanguageCatalog.English.Code);
        foreach (var language in LanguageCatalog.All)
        {
            var table = Table(language.Code);
            foreach (var (key, text) in english)
            {
                Assert.True(Placeholders(text) == Placeholders(table[key]), $"{language.Code}: '{key}' has different placeholders.");
            }
        }
    }

    [Fact]
    public void Every_key_built_from_game_data_exists()
    {
        // Many keys are built at runtime from enum names (e.g. $"shift.{shift}"), so a typo or
        // a new enum value would only show up as [missing.key] on screen. This test lists them all.
        var keys = new List<string>();
        keys.AddRange(Enum.GetValues<ShiftId>().SelectMany(shift => new[] { $"shift.{shift}", $"shift.{shift}.help" }));
        keys.AddRange(Enum.GetValues<MinigameId>().SelectMany(id => new[] { $"mini.{id}", $"mini.{id}.help", $"mini.{id}.won", $"mini.{id}.lost" }));
        keys.AddRange(Enumerable.Range(0, MeetingGame.WordCount).Select(index => $"mini.word.{index}"));
        keys.AddRange(Enum.GetValues<ThemeId>().Select(theme => $"theme.{theme}"));
        keys.AddRange(new[] { "capture.screenshotSaved", "capture.recordingStarted", "capture.videoSaved", "capture.ffmpegMissing", "capture.failed" });

        var table = Table(LanguageCatalog.English.Code);
        var missing = keys.Where(key => !table.ContainsKey(key)).ToArray();

        Assert.True(missing.Length == 0, "Missing keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_displayed_text_fits_the_font_character_set()
    {
        var texts = LanguageCatalog.All.SelectMany(language => Table(language.Code).Values)
            .Concat(LanguageCatalog.All.Select(language => language.NativeName))
            .Append(GameInfo.TitleTop);

        foreach (var text in texts)
        {
            var unsupported = text.Where(c => !IsSupportedByFont(c)).ToArray();
            Assert.True(unsupported.Length == 0, $"'{text}' has unsupported characters: {new string(unsupported)}");
        }
    }

    [Fact]
    public void Translates_and_switches_language_at_runtime()
    {
        var localizer = LoadLocalizer("en");
        Assert.Equal("Quick shift", localizer.Get("menu.quickShift"));

        localizer.SetLanguage("pt-BR");

        Assert.Equal("Turno rápido", localizer.Get("menu.quickShift"));
        Assert.Equal("Minijogos vencidos: 2 de 3", localizer.Format("mini.result", 2, 3));
        Assert.Equal("Elige tu idioma", localizer.GetIn("es", "language.choose"));
    }

    [Fact]
    public void Unknown_key_is_shown_in_brackets()
    {
        Assert.Equal("[nope]", LoadLocalizer("en").Get("nope"));
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        Assert.Equal(LanguageCatalog.English, LoadLocalizer("xx").Current);
    }

    [Fact]
    public void Wrapped_texts_fit_their_panels_in_every_language()
    {
        foreach (var language in LanguageCatalog.All)
        {
            foreach (var (key, text) in Table(language.Code))
            {
                var (lines, limit) = key switch
                {
                    _ when key.StartsWith("shift.") && key.EndsWith(".help") => (Lines(text, CareerScene.TouchCardTextWidth, 0.65f), 3),
                    "career.stars" => (Lines(text, CareerScene.TouchCardTextWidth, 0.55f), 2),
                    _ when key.StartsWith("mini.end.") => (Lines(text, 700f, 0.65f), 2),
                    _ => (0, 0),
                };

                Assert.True(lines <= limit, $"{language.Code}: '{key}' needs {lines} lines.");
            }
        }
    }

    [Fact]
    public void Single_line_texts_fit_in_every_language()
    {
        // Widest room for each group of texts: (start of the key, end of the key, text size, pixels).
        var limits = new (string Prefix, string Suffix, float Scale, float Width)[]
        {
            ("mini.", ".help", MinigameScene.HelpScale, MinigameScene.HelpWidth),
            ("mini.", ".won", 0.95f, 1240f),
            ("mini.", ".lost", 0.95f, 1240f),
            ("mini.controls", "", 0.7f, 1240f),
            ("mini.result", "", 0.8f, 740f),
            ("mini.word.", "", MinigameArt.WordScale, 2f * MeetingGame.WordHalfWidth),

            // The menu leaves 24 pixels on each side; the stars start 300 pixels from the center.
            ("shift.", "", CareerScene.RowTextScale, CareerScene.RowWidth - 48f - 90f),
            ("shift.", "", CareerScene.TouchRowTextScale, CareerScene.TouchRowWidth - 48f),
            ("shift.", "", CareerScene.TouchCardTitleScale, CareerScene.TouchCardTextWidth),
            ("career.reset", "", CareerScene.TouchRowTextScale, CareerScene.TouchRowWidth - 48f),
            ("quit.confirm", "", 1f, 760f),
        };
        foreach (var language in LanguageCatalog.All)
        {
            foreach (var (key, text) in Table(language.Code))
            {
                foreach (var limit in limits.Where(limit => key.StartsWith(limit.Prefix) && key.EndsWith(limit.Suffix) && !(limit.Suffix.Length == 0 && key.EndsWith(".help"))))
                {
                    var number = limit.Prefix == "shift." ? 3 : 0;
                    Assert.True((text.Length + number) * UiCharacterWidth * limit.Scale <= limit.Width, $"{language.Code}: '{key}' is too long.");
                }
            }
        }
    }

    /// <summary>Width of every character of the UI font at scale 1: Anonymous Pro is monospaced.</summary>
    private const float UiCharacterWidth = 20f;

    private static int Lines(string text, float width, float scale) =>
        Renderer.WrapLines(text, width, line => line.Length * UiCharacterWidth * scale).Count;

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).OrderBy(value => value));
}

public class JsonFileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "backrooms-tests-" + Guid.NewGuid());

    private string FilePath(string name) => Path.Combine(_directory, name);

    private FileSaves Storage() => new(new SaveFolder(_directory, IsTemporary: false));

    private JsonFileStore<GameSettings> SettingsStore() =>
        new(Storage(), "settings.json", settings => settings.Sanitize(LanguageCatalog.Codes));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_returns_defaults_without_language()
    {
        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(80, settings.MasterVolume);
    }

    [Fact]
    public void Settings_round_trip()
    {
        var store = SettingsStore();
        var original = new GameSettings
        {
            Language = "de",
            MasterVolume = 30,
            MusicVolume = 10,
            Theme = ThemeId.Paper,
            VisualEffects = false,
        };
        original.QuickShift.Minigame = MinigameId.Maze;
        original.QuickShift.IsHard = true;
        original.QuickShift.HasBoss = false;
        store.Save(original);

        var loaded = store.Load();

        Assert.Equal("de", loaded.Language);
        Assert.Equal(30, loaded.MasterVolume);
        Assert.Equal(10, loaded.MusicVolume);
        Assert.Equal(ThemeId.Paper, loaded.Theme);
        Assert.False(loaded.VisualEffects);
        Assert.Equal(MinigameId.Maze, loaded.QuickShift.Minigame);
        Assert.True(loaded.QuickShift.IsHard);
        Assert.False(loaded.QuickShift.HasBoss);
    }

    [Fact]
    public void Corrupted_file_falls_back_to_defaults()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath("settings.json"), "{ not json");

        Assert.Equal(80, SettingsStore().Load().SfxVolume);
    }

    [Fact]
    public void Out_of_range_values_are_sanitized()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            FilePath("settings.json"),
            """{ "Language": "klingon", "MasterVolume": 400, "SfxVolume": -3, "Control": "Gamepad", "QuickShift": { "Minutes": 4, "Count": 99 } }""");

        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(100, settings.MasterVolume);
        Assert.Equal(0, settings.SfxVolume);
        Assert.Equal(QuickShiftSettings.MaxCount, settings.QuickShift.Count);
    }

    [Fact]
    public void Career_round_trip()
    {
        var store = new JsonFileStore<CareerProgress>(Storage(), "career.json", career => career.Sanitize());
        var career = new CareerProgress();
        career.Record(ShiftId.FirstDay, 2);
        store.Save(career);

        var loaded = store.Load();

        Assert.Equal(2, loaded.RecordOf(ShiftId.FirstDay).Stars);
        Assert.Equal(1, loaded.RecordOf(ShiftId.FirstDay).Attempts);
    }
}

public class SaveFolderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "infinite-backrooms-manager-folders-" + Guid.NewGuid());

    private string Place(string name) => Path.Combine(_root, name);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void The_first_place_that_works_is_used_and_nothing_is_left_behind()
    {
        var folder = SaveFolder.Choose(new[] { () => Place("first"), () => Place("second") }, Place("temporary"));

        Assert.Equal(new SaveFolder(Path.Combine(Place("first"), SaveFolder.FolderName), IsTemporary: false), folder);
        Assert.Empty(Directory.GetFileSystemEntries(folder.FullPath));
        Assert.False(Directory.Exists(Place("second")));
    }

    [Fact]
    public void Empty_failing_and_unusable_places_are_skipped()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Place("file"), "a file cannot hold a folder");

        var folder = SaveFolder.Choose(
            new Func<string>[]
            {
                () => string.Empty,
                () => throw new UnauthorizedAccessException(),
                () => throw new IOException(),
                () => Place("file"),
                () => Place("home"),
            },
            Place("temporary"));

        Assert.False(folder.IsTemporary);
        Assert.StartsWith(Place("home"), folder.FullPath, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_any_place_saves_are_temporary_but_still_work()
    {
        var folder = SaveFolder.Choose(new[] { () => string.Empty }, Place("temporary"));
        var store = new JsonFileStore<GameSettings>(new FileSaves(folder), "settings.json");

        store.Save(new GameSettings { MusicVolume = 10 });

        Assert.True(folder.IsTemporary);
        Assert.Equal(10, store.Load().MusicVolume);
    }
}

public class ToneGeneratorTests
{
    [Fact]
    public void Generates_16_bit_mono_pcm_of_the_requested_length()
    {
        var buffer = ToneGenerator.Generate(440f, 440f, 0.1f);

        Assert.Equal((int)(ToneGenerator.SampleRate * 0.1f) * 2, buffer.Length);
    }

    [Fact]
    public void Samples_stay_within_the_requested_amplitude()
    {
        var buffer = ToneGenerator.Generate(300f, 900f, 0.2f, Waveform.Triangle, amplitude: 0.5f);

        for (var i = 0; i < buffer.Length; i += 2)
        {
            var sample = (short)(buffer[i] | (buffer[i + 1] << 8));
            Assert.InRange(Math.Abs((int)sample), 0, (int)(short.MaxValue * 0.5f) + 1);
        }
    }
}

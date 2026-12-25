using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using InfiniteBackroomsManager.Audio;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;
using InfiniteBackroomsManager.Input;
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
        foreach (var shift in Enum.GetValues<ShiftId>())
        {
            keys.AddRange(new[] { $"shift.{shift}", $"shift.{shift}.description", $"shift.{shift}.help", $"intro.{shift}", $"outro.{shift}" });
        }

        keys.AddRange(Enum.GetValues<Category>().SelectMany(category => new[] { $"category.{category}", $"symptom.{category}" }));
        keys.AddRange(Enum.GetValues<ObjectKind>().Select(kind => $"object.{kind}"));
        keys.AddRange(Enum.GetValues<EntityKind>().Select(kind => $"entity.{kind}"));
        keys.AddRange(Sides.All.Select(side => $"side.{side}"));
        keys.AddRange(Enum.GetValues<DenialReason>().Select(reason => $"denied.{reason}"));
        keys.AddRange(Enum.GetValues<InteractionKind>().Where(kind => kind is not (InteractionKind.None or InteractionKind.Denied)).Select(kind => $"use.{kind}"));
        keys.AddRange(Enum.GetValues<VisitorLevel>().Select(level => $"visitors.{level}"));
        keys.AddRange(Enum.GetValues<ThemeId>().Select(theme => $"theme.{theme}"));
        keys.AddRange(Enum.GetValues<ControlScheme>().SelectMany(scheme => new[] { ControlSchemes.NameKey(scheme), ControlSchemes.HelpKey(scheme) }));
        keys.AddRange(new[] { "capture.screenshotSaved", "capture.recordingStarted", "capture.videoSaved", "capture.ffmpegMissing", "capture.failed" });
        keys.AddRange(new[] { "outro.quick", "outro.failed", "outro.fired", "career.needs.one", "career.locked.help.one" });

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
        Assert.Equal("Turno 3", localizer.Format("intro.shift", 3));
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
    public void Memos_help_and_remarks_fit_their_panels_in_every_language()
    {
        foreach (var language in LanguageCatalog.All)
        {
            foreach (var (key, text) in Table(language.Code))
            {
                var lines = key switch
                {
                    _ when key.StartsWith("intro.") && Enum.TryParse<ShiftId>(key[6..], out _) => (Lines(text, ShiftIntroScene.TextWidth, ShiftIntroScene.MemoScale), ShiftIntroScene.MemoLines),
                    _ when key.StartsWith("shift.") && key.EndsWith(".help") => (Lines(text, ShiftIntroScene.TextWidth, ShiftIntroScene.HelpScale), ShiftIntroScene.HelpLines),
                    _ when key.StartsWith("outro.") => (Lines(text, ResultScene.RemarkWidth, ResultScene.RemarkScale), 3),
                    _ => (0, 0),
                };

                Assert.True(lines.Item1 <= lines.Item2, $"{language.Code}: '{key}' needs {lines.Item1} lines.");
            }
        }
    }

    [Fact]
    public void Single_line_texts_fit_in_every_language()
    {
        // Widest room for each group of texts: (start of the key, text size, pixels).
        var limits = new (string Prefix, float Scale, float Width)[]
        {
            ("hud.", ShiftHud.CaptionScale, ShiftHud.CaptionWidth),
            ("category.", ShiftHud.OrderScale, ShiftHud.OrderWidth),
            ("category.", 0.48f, 142f),
            ("symptom.", 0.55f, 430f),
            ("form.manual", 0.55f, 500f),
            ("form.hint", 0.5f, 790f),
            ("object.", 0.6f, 226f),
            ("result.star.", 0.55f, 262f),
            ("control.", 0.7f, 1240f),
            ("goal.", 0.55f, 410f),
            ("banner.", 0.62f, 700f),
            ("denied.", 0.55f, 700f),
        };
        foreach (var language in LanguageCatalog.All)
        {
            foreach (var (key, text) in Table(language.Code))
            {
                foreach (var (_, scale, width) in limits.Where(limit => key.StartsWith(limit.Prefix)))
                {
                    Assert.True(text.Length * UiCharacterWidth * scale <= width, $"{language.Code}: '{key}' is too long.");
                }
            }
        }
    }

    [Fact]
    public void Shift_names_do_not_touch_the_stars_they_need_in_any_language()
    {
        // The menu leaves 24 pixels on each side of a row; the two texts need a gap between them.
        const float room = CareerScene.RowWidth - 2f * 24f - 24f;
        foreach (var language in LanguageCatalog.All)
        {
            var text = LoadLocalizer(language.Code);
            foreach (var shift in ShiftCatalog.All.Where(shift => shift.StarsToUnlock > 0))
            {
                var characters = 4 + text.Get($"shift.{shift.Id}").Length + text.Format(CareerScene.StarsKey("career.needs", shift.StarsToUnlock), shift.StarsToUnlock).Length;

                Assert.True(characters * UiCharacterWidth * CareerScene.RowTextScale <= room, $"{language.Code}: the row of {shift.Id} is too long.");
            }
        }
    }

    [Fact]
    public void One_star_is_singular()
    {
        var text = LoadLocalizer("pt-BR");

        Assert.Equal("Exige 1 estrela", text.Format(CareerScene.StarsKey("career.needs", 1), 1));
        Assert.Equal("Exige 3 estrelas", text.Format(CareerScene.StarsKey("career.needs", 3), 3));
    }

    /// <summary>Width of every character of the UI font at scale 1: Anonymous Pro is monospaced.</summary>
    private const float UiCharacterWidth = 20f;

    /// <summary>Height of a line of the UI font at scale 1.</summary>
    private const float UiLineSpacing = 37f;

    private static int Lines(string text, float width, float scale) =>
        Renderer.WrapLines(text, width, line => line.Length * UiCharacterWidth * scale).Count;

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).OrderBy(value => value));
}

public class JsonFileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "backrooms-tests-" + Guid.NewGuid());

    private string FilePath(string name) => Path.Combine(_directory, name);

    private JsonFileStore<GameSettings> SettingsStore() =>
        new(FilePath("settings.json"), settings => settings.Sanitize(LanguageCatalog.Codes));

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
        Assert.Equal(ControlScheme.Keyboard, settings.Control);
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
            Control = ControlScheme.Gamepad,
            Theme = ThemeId.Paper,
            VisualEffects = false,
        };
        original.QuickShift.Minutes = 5;
        original.QuickShift.Visitors = VisitorLevel.Crowded;
        original.QuickShift.Phenomena = true;
        store.Save(original);

        var loaded = store.Load();

        Assert.Equal("de", loaded.Language);
        Assert.Equal(30, loaded.MasterVolume);
        Assert.Equal(10, loaded.MusicVolume);
        Assert.Equal(ControlScheme.Gamepad, loaded.Control);
        Assert.Equal(ThemeId.Paper, loaded.Theme);
        Assert.False(loaded.VisualEffects);
        Assert.Equal(5, loaded.QuickShift.Minutes);
        Assert.Equal(VisitorLevel.Crowded, loaded.QuickShift.Visitors);
        Assert.True(loaded.QuickShift.Phenomena);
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
            """{ "Language": "klingon", "MasterVolume": 400, "SfxVolume": -3, "QuickShift": { "Minutes": 99 } }""");

        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(100, settings.MasterVolume);
        Assert.Equal(0, settings.SfxVolume);
        Assert.Equal(QuickShiftSettings.MaxMinutes, settings.QuickShift.Minutes);
    }

    [Fact]
    public void Career_round_trip()
    {
        var store = new JsonFileStore<CareerProgress>(FilePath("career.json"), career => career.Sanitize());
        var career = new CareerProgress();
        career.Record(ShiftId.FirstDay, new ShiftResult(EndCause.ClockedOut, 3, 2, 4, 0, new AuditReport(4, 0, 0, 0, 1)));
        store.Save(career);

        var loaded = store.Load();

        Assert.Equal(2, loaded.RecordOf(ShiftId.FirstDay).Stars);
        Assert.Equal(1, loaded.RecordOf(ShiftId.FirstDay).Attempts);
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

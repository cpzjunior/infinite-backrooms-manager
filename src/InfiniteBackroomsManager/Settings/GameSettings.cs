using System;
using System.Collections.Generic;
using System.Linq;

namespace InfiniteBackroomsManager.Settings;

/// <summary>Input device that controls the manager.</summary>
public enum ControlScheme
{
    /// <summary>Keyboard (default).</summary>
    Keyboard,

    /// <summary>Left stick or D-pad, and the face buttons.</summary>
    Gamepad,
}

/// <summary>Color scheme of the menus and the HUD. The actual colors live in <c>Rendering/Themes.cs</c>.</summary>
public enum ThemeId
{
    /// <summary>Old wallpaper under fluorescent lamps (default).</summary>
    Fluorescent,

    /// <summary>Green phosphor, like an old monitor.</summary>
    RetroGreen,

    /// <summary>Purple and orange.</summary>
    Sunset,

    /// <summary>Light theme.</summary>
    Paper,
}

/// <summary>
/// Player preferences persisted between sessions. Plain settable properties, because the
/// object is saved and loaded as JSON.
/// </summary>
public sealed class GameSettings
{
    /// <summary>Highest value of every volume.</summary>
    public const int MaxVolume = 100;

    /// <summary>Null until the player picks a language on first launch.</summary>
    public string? Language { get; set; }

    /// <summary>Overall volume (0-100), applied on top of music and effects.</summary>
    public int MasterVolume { get; set; } = 80;

    /// <summary>Menu music volume (0-100).</summary>
    public int MusicVolume { get; set; } = 60;

    /// <summary>Sound effects volume (0-100).</summary>
    public int SfxVolume { get; set; } = 80;

    /// <summary>Device that controls the manager.</summary>
    public ControlScheme Control { get; set; } = ControlScheme.Keyboard;

    /// <summary>Borderless fullscreen instead of a window.</summary>
    public bool Fullscreen { get; set; }

    /// <summary>Color scheme.</summary>
    public ThemeId Theme { get; set; } = ThemeId.Fluorescent;

    /// <summary>Screen shake and particles. Some players find motion effects uncomfortable.</summary>
    public bool VisualEffects { get; set; } = true;

    /// <summary>Last choices made on the quick shift screen.</summary>
    public QuickShiftSettings QuickShift { get; set; } = new();

    /// <summary>Fixes values that may have been hand-edited or saved by an older version.</summary>
    /// <param name="supportedLanguages">Language codes the game knows.</param>
    public void Sanitize(IEnumerable<string> supportedLanguages)
    {
        MasterVolume = Math.Clamp(MasterVolume, 0, MaxVolume);
        MusicVolume = Math.Clamp(MusicVolume, 0, MaxVolume);
        SfxVolume = Math.Clamp(SfxVolume, 0, MaxVolume);
        Control = Enum.IsDefined(Control) ? Control : ControlScheme.Keyboard;
        Theme = Enum.IsDefined(Theme) ? Theme : ThemeId.Fluorescent;

        if (Language is not null && !supportedLanguages.Contains(Language))
        {
            Language = null;
        }

        QuickShift ??= new QuickShiftSettings();
        QuickShift.Sanitize();
    }
}

namespace InfiniteBackroomsManager;

/// <summary>Constants that describe the game as a whole.</summary>
public static class GameInfo
{
    /// <summary>First line of the title (never translated: it is the brand).</summary>
    public const string TitleTop = "INFINITE BACKROOMS";

    /// <summary>Second line of the title.</summary>
    public const string TitleBottom = "MANAGER";

    /// <summary>Name of the window and of the capture folders.</summary>
    public const string WindowTitle = "Infinite Backrooms Manager";

    /// <summary>Version shown on the main menu.</summary>
    public const string Version = "v1.1.0";

    /// <summary>
    /// True in Debug builds (the default of <c>dotnet run</c>). Enables cheat keys such as
    /// ending a shift; Release builds never include them.
    /// </summary>
    public static bool IsDebugBuild { get; } =
#if DEBUG
        true;
#else
        false;
#endif

    /// <summary>Width of the fixed virtual resolution; the window is scaled with letterboxing.</summary>
    public const int VirtualWidth = 1280;

    /// <summary>Height of the fixed virtual resolution.</summary>
    public const int VirtualHeight = 720;
}

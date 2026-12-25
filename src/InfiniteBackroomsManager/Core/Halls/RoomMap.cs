namespace InfiniteBackroomsManager.Core.Halls;

/// <summary>Measures of a room. Every minigame but the hallway happens in one of this size.</summary>
public static class RoomMap
{
    /// <summary>Floor tiles in a row.</summary>
    public const int Columns = 32;

    /// <summary>Rows of floor tiles.</summary>
    public const int Rows = 16;

    /// <summary>Side of a floor tile, in room pixels.</summary>
    public const float CellSize = 40f;

    /// <summary>Width of a room in room pixels.</summary>
    public const float Width = Columns * CellSize;

    /// <summary>Height of a room in room pixels.</summary>
    public const float Height = Rows * CellSize;
}

using Microsoft.Xna.Framework;
using InfiniteBackroomsManager.Core.Halls;
using NVector2 = System.Numerics.Vector2;

namespace InfiniteBackroomsManager.Rendering;

/// <summary>
/// Where the room sits on the 1280x720 virtual screen. Core works in room pixels with the
/// origin at the room's top-left corner; this is the single place that converts between
/// room coordinates and screen coordinates.
/// </summary>
public static class RoomLayout
{
    /// <summary>Height of the HUD bar above the room.</summary>
    public const float HudHeight = 80f;

    /// <summary>Screen position of the room's top-left corner.</summary>
    public static readonly Vector2 Origin = new(0f, HudHeight);

    /// <summary>Converts a room position to the screen.</summary>
    /// <param name="roomPoint">Point in room pixels.</param>
    public static Vector2 ToScreen(NVector2 roomPoint) => new(Origin.X + roomPoint.X, Origin.Y + roomPoint.Y);

    /// <summary>Screen rectangle of a cell.</summary>
    /// <param name="cell">Grid position.</param>
    public static Rectangle CellBounds(Cell cell) => new(
        (int)(Origin.X + cell.Column * RoomMap.CellSize),
        (int)(Origin.Y + cell.Row * RoomMap.CellSize),
        (int)RoomMap.CellSize,
        (int)RoomMap.CellSize);

    /// <summary>Screen area covered by the room.</summary>
    public static Rectangle Bounds => new((int)Origin.X, (int)Origin.Y, (int)RoomMap.Width, (int)RoomMap.Height);
}

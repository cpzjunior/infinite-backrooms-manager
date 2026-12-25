using System;
using System.Collections.Generic;
using System.Numerics;

namespace InfiniteBackroomsManager.Core.Halls;

/// <summary>The four sides of a room, clockwise from the top.</summary>
public enum Side
{
    /// <summary>Top of the screen.</summary>
    North,

    /// <summary>Right of the screen.</summary>
    East,

    /// <summary>Bottom of the screen.</summary>
    South,

    /// <summary>Left of the screen.</summary>
    West,
}

/// <summary>Small helpers for <see cref="Side"/>.</summary>
public static class Sides
{
    /// <summary>All four sides.</summary>
    public static readonly IReadOnlyList<Side> All = new[] { Side.North, Side.East, Side.South, Side.West };

    /// <summary>The side across the room.</summary>
    /// <param name="side">A side.</param>
    public static Side Opposite(this Side side) => (Side)(((int)side + 2) % 4);

    /// <summary>Unit vector that points at the side (Y grows downward).</summary>
    /// <param name="side">A side.</param>
    public static Vector2 ToVector(this Side side) => side switch
    {
        Side.North => new Vector2(0f, -1f),
        Side.East => new Vector2(1f, 0f),
        Side.South => new Vector2(0f, 1f),
        _ => new Vector2(-1f, 0f),
    };
}

/// <summary>Address of a room in the endless grid. The storeroom is at (0, 0).</summary>
/// <param name="X">Rooms to the east of the storeroom (negative: west).</param>
/// <param name="Y">Rooms to the south of the storeroom (negative: north).</param>
public readonly record struct RoomCoord(int X, int Y)
{
    /// <summary>The storeroom.</summary>
    public static readonly RoomCoord Home = new(0, 0);

    /// <summary>True for the storeroom.</summary>
    public bool IsHome => X == 0 && Y == 0;

    /// <summary>Fewest rooms to cross to reach the storeroom.</summary>
    public int DistanceFromHome => Math.Abs(X) + Math.Abs(Y);

    /// <summary>The room behind a side.</summary>
    /// <param name="side">Which side.</param>
    public RoomCoord Neighbor(Side side)
    {
        var step = side.ToVector();
        return new RoomCoord(X + (int)step.X, Y + (int)step.Y);
    }

    /// <summary>The side to leave the storeroom by to go toward this room: the longer of the two axes.</summary>
    public Side DirectionFromHome => Math.Abs(X) >= Math.Abs(Y)
        ? (X >= 0 ? Side.East : Side.West)
        : (Y >= 0 ? Side.South : Side.North);
}

/// <summary>A square of a room.</summary>
/// <param name="Column">0 to 31, from the left.</param>
/// <param name="Row">0 to 15, from the top.</param>
public readonly record struct Cell(int Column, int Row);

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

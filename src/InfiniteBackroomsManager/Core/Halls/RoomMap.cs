using System;
using System.Collections.Generic;
using System.Numerics;

namespace InfiniteBackroomsManager.Core.Halls;

/// <summary>How the inside of a room is arranged.</summary>
public enum RoomStyle
{
    /// <summary>The storeroom: shelves, desk and counter.</summary>
    Storeroom,

    /// <summary>Nothing but carpet.</summary>
    Empty,

    /// <summary>Rows of columns that hold nothing up.</summary>
    Pillars,

    /// <summary>Long partitions with gaps.</summary>
    Partitions,

    /// <summary>Small offices without desks, chairs or people.</summary>
    Cubicles,

    /// <summary>Walls placed by somebody who never saw a plan.</summary>
    Clutter,
}

/// <summary>A piece of furniture that helps the player to recognize a room.</summary>
public enum Landmark
{
    /// <summary>Nothing to remember.</summary>
    None,

    /// <summary>A plastic plant.</summary>
    Plant,

    /// <summary>A water cooler.</summary>
    WaterCooler,

    /// <summary>A lonely chair.</summary>
    Chair,

    /// <summary>A stain on the carpet.</summary>
    Stain,

    /// <summary>A motivational poster lying on the floor.</summary>
    Poster,
}

/// <summary>
/// One room: a grid of 32 x 16 cells that are either floor or something solid. It never changes
/// after it is built; when the corridors shift, a new map replaces the old one.
/// </summary>
public sealed class RoomMap
{
    /// <summary>Cells in a row.</summary>
    public const int Columns = 32;

    /// <summary>Rows of cells.</summary>
    public const int Rows = 16;

    /// <summary>Side of a cell, in room pixels.</summary>
    public const float CellSize = 40f;

    /// <summary>Width of a room in room pixels.</summary>
    public const float Width = Columns * CellSize;

    /// <summary>Height of a room in room pixels.</summary>
    public const float Height = Rows * CellSize;

    /// <summary>First column of the doors in the north and south walls (they are four cells wide).</summary>
    public const int DoorColumn = 14;

    /// <summary>First row of the doors in the east and west walls.</summary>
    public const int DoorRow = 6;

    /// <summary>Width of every door, in cells.</summary>
    public const int DoorCells = 4;

    private readonly bool[] _solid;
    private readonly bool[] _open;

    /// <summary>Stores a finished room (see <see cref="RoomGenerator"/>).</summary>
    /// <param name="coord">Address of the room.</param>
    /// <param name="solid">One flag per cell, row by row.</param>
    /// <param name="open">One flag per <see cref="Side"/>: is there a door?</param>
    /// <param name="style">How the inside is arranged.</param>
    /// <param name="landmark">Furniture to remember the room by.</param>
    /// <param name="sign">Where the sign on the floor says the storeroom is; null without a sign.</param>
    public RoomMap(RoomCoord coord, bool[] solid, bool[] open, RoomStyle style, Landmark landmark, Side? sign)
    {
        Coord = coord;
        _solid = solid;
        _open = open;
        Style = style;
        Landmark = landmark;
        Sign = sign;
    }

    /// <summary>Address of the room.</summary>
    public RoomCoord Coord { get; }

    /// <summary>How the inside is arranged.</summary>
    public RoomStyle Style { get; }

    /// <summary>Furniture to remember the room by.</summary>
    public Landmark Landmark { get; }

    /// <summary>Where the sign says the storeroom is. Signs may be wrong.</summary>
    public Side? Sign { get; }

    /// <summary>True if a side has a door.</summary>
    /// <param name="side">Which side.</param>
    public bool IsOpen(Side side) => _open[(int)side];

    /// <summary>True if nobody can stand on the cell. Cells beyond a door count as floor.</summary>
    /// <param name="cell">The cell.</param>
    public bool IsSolid(Cell cell)
    {
        // Outside the grid, the answer is that of the border cell next to it: a door leads
        // out, a wall does not.
        var column = Math.Clamp(cell.Column, 0, Columns - 1);
        var row = Math.Clamp(cell.Row, 0, Rows - 1);
        return _solid[row * Columns + column];
    }

    /// <summary>True if the cell belongs to the room.</summary>
    /// <param name="cell">The cell.</param>
    public static bool Contains(Cell cell) => cell.Column is >= 0 and < Columns && cell.Row is >= 0 and < Rows;

    /// <summary>The cell under a point.</summary>
    /// <param name="point">Position in room pixels.</param>
    public static Cell CellAt(Vector2 point) => new((int)MathF.Floor(point.X / CellSize), (int)MathF.Floor(point.Y / CellSize));

    /// <summary>Center of a cell in room pixels.</summary>
    /// <param name="cell">The cell.</param>
    public static Vector2 CenterOf(Cell cell) => new((cell.Column + 0.5f) * CellSize, (cell.Row + 0.5f) * CellSize);

    /// <summary>The cell in the doorway of a side where walkers go through.</summary>
    /// <param name="side">Which side.</param>
    public static Cell DoorCell(Side side) => side switch
    {
        Side.North => new Cell(DoorColumn + 1, 0),
        Side.South => new Cell(DoorColumn + 1, Rows - 1),
        Side.West => new Cell(0, DoorRow + 1),
        _ => new Cell(Columns - 1, DoorRow + 1),
    };

    /// <summary>The free cell closest to a point. Used when a wall appears where an object was lying.</summary>
    /// <param name="point">Position in room pixels.</param>
    public Vector2 NearestFree(Vector2 point)
    {
        if (!IsSolid(CellAt(point)) && Contains(CellAt(point)))
        {
            return point;
        }

        var best = new Vector2(Width / 2f, Height / 2f);
        var bestDistance = float.MaxValue;
        foreach (var cell in FreeCells())
        {
            var center = CenterOf(cell);
            var distance = Vector2.DistanceSquared(center, point);
            if (distance < bestDistance)
            {
                best = center;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>Every floor cell away from the outer walls and doors.</summary>
    public IEnumerable<Cell> FreeCells()
    {
        for (var row = 1; row < Rows - 1; row++)
        {
            for (var column = 1; column < Columns - 1; column++)
            {
                if (!_solid[row * Columns + column])
                {
                    yield return new Cell(column, row);
                }
            }
        }
    }

    /// <summary>
    /// Moves a square body, one axis at a time, so that walking diagonally into a wall slides
    /// along it instead of stopping.
    /// </summary>
    /// <param name="position">Center of the body.</param>
    /// <param name="delta">Wanted movement; must be shorter than a cell.</param>
    /// <param name="halfSize">Half of the side of the body.</param>
    /// <returns>The new center.</returns>
    public Vector2 Move(Vector2 position, Vector2 delta, float halfSize)
    {
        var horizontal = position with { X = position.X + delta.X };
        if (!Overlaps(horizontal, halfSize))
        {
            position = horizontal;
        }

        var vertical = position with { Y = position.Y + delta.Y };
        return Overlaps(vertical, halfSize) ? position : vertical;
    }

    /// <summary>True if a square body touches something solid.</summary>
    /// <param name="center">Center of the body.</param>
    /// <param name="halfSize">Half of its side.</param>
    public bool Overlaps(Vector2 center, float halfSize)
    {
        var first = CellAt(center - new Vector2(halfSize));
        var last = CellAt(center + new Vector2(halfSize));
        for (var row = first.Row; row <= last.Row; row++)
        {
            for (var column = first.Column; column <= last.Column; column++)
            {
                if (IsSolid(new Cell(column, row)))
                {
                    return true;
                }
            }
        }

        return false;
    }
}

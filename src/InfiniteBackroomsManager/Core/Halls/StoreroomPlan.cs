using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Core.Halls;

/// <summary>What a piece of storeroom furniture is for.</summary>
public enum StationKind
{
    /// <summary>Stores the objects of one category.</summary>
    Shelf,

    /// <summary>Where objects are cataloged and repaired.</summary>
    Desk,

    /// <summary>Where orders are delivered.</summary>
    Counter,
}

/// <summary>A piece of storeroom furniture.</summary>
/// <param name="Kind">What it is for.</param>
/// <param name="Category">Category of a shelf; null for the desk and the counter.</param>
/// <param name="Min">Top-left corner in room pixels.</param>
/// <param name="Max">Bottom-right corner in room pixels.</param>
/// <param name="Front">Free cell where entities (and the simulation bot) stand to use it.</param>
public sealed record Station(StationKind Kind, Category? Category, Vector2 Min, Vector2 Max, Cell Front)
{
    /// <summary>Center of the furniture.</summary>
    public Vector2 Center => (Min + Max) / 2f;

    /// <summary>Distance from a point to the edge of the furniture (0 inside).</summary>
    /// <param name="point">Position in room pixels.</param>
    public float DistanceTo(Vector2 point) => Vector2.Distance(point, Vector2.Clamp(point, Min, Max));
}

/// <summary>
/// The storeroom, the only room drawn by hand. The text map below is the level: editing it moves
/// the furniture, because everything else is read from it.
/// </summary>
public static class StoreroomPlan
{
    /// <summary>
    /// <c>#</c> wall, <c>K</c> desk, <c>C</c> counter, <c>0</c> to <c>4</c> the shelf of the category with that
    /// number (see <see cref="Category"/>).
    /// </summary>
    private static readonly string[] Rows =
    {
        "##############....##############",
        "#..............................#",
        "#...111111............222222...#",
        "#...111111............222222...#",
        "#..............................#",
        "#..............................#",
        "................................",
        ".........KKK........CCC.........",
        ".........KKK........CCC.........",
        "................................",
        "#..............................#",
        "#..............................#",
        "#...000000...444444...333333...#",
        "#...000000...444444...333333...#",
        "#..............................#",
        "##############....##############",
    };

    /// <summary>Every piece of furniture.</summary>
    public static readonly IReadOnlyList<Station> Stations = FindStations();

    /// <summary>The desk where objects are cataloged.</summary>
    public static readonly Station Desk = Stations.Single(station => station.Kind == StationKind.Desk);

    /// <summary>The counter where orders are delivered.</summary>
    public static readonly Station Counter = Stations.Single(station => station.Kind == StationKind.Counter);

    /// <summary>The shelf of a category.</summary>
    /// <param name="category">Which category.</param>
    public static Station ShelfOf(Category category) => Stations.Single(station => station.Category == category);

    /// <summary>Solid cells of the storeroom, row by row.</summary>
    public static bool[] SolidCells() => Rows.SelectMany(row => row.Select(character => character != '.')).ToArray();

    private static List<Station> FindStations()
    {
        // Every furniture character forms one rectangle, so its corners are enough to find it.
        var stations = new List<Station>();
        foreach (var character in Rows.SelectMany(row => row).Distinct().Where(character => character is not ('#' or '.')))
        {
            var cells = new List<Cell>();
            for (var row = 0; row < RoomMap.Rows; row++)
            {
                for (var column = 0; column < RoomMap.Columns; column++)
                {
                    if (Rows[row][column] == character)
                    {
                        cells.Add(new Cell(column, row));
                    }
                }
            }

            var left = cells.Min(cell => cell.Column);
            var right = cells.Max(cell => cell.Column);
            var top = cells.Min(cell => cell.Row);
            var bottom = cells.Max(cell => cell.Row);

            // Shelves are used from the side that faces the middle of the room.
            var front = new Cell((left + right) / 2, top < RoomMap.Rows / 2 ? bottom + 1 : top - 1);
            stations.Add(new Station(
                character switch { 'K' => StationKind.Desk, 'C' => StationKind.Counter, _ => StationKind.Shelf },
                char.IsDigit(character) ? (Category)(character - '0') : null,
                new Vector2(left, top) * RoomMap.CellSize,
                new Vector2(right + 1, bottom + 1) * RoomMap.CellSize,
                front));
        }

        return stations;
    }
}

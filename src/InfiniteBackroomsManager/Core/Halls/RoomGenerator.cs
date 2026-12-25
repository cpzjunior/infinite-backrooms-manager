using System;
using System.Collections.Generic;

namespace InfiniteBackroomsManager.Core.Halls;

/// <summary>
/// Builds the inside of a room from its address and a seed. Two rules keep every room fair: the
/// two central aisles are always free, so all doors are connected, and pockets that cannot
/// be reached are filled in, so nothing ever lies where nobody can go.
/// </summary>
public static class RoomGenerator
{
    /// <summary>Builds the storeroom, which is always the same.</summary>
    public static RoomMap BuildStoreroom() =>
        new(RoomCoord.Home, StoreroomPlan.SolidCells(), new[] { true, true, true, true }, RoomStyle.Storeroom, Landmark.None, null);

    /// <summary>Builds any other room.</summary>
    /// <param name="coord">Address of the room.</param>
    /// <param name="seed">Seed of the shift.</param>
    /// <param name="epoch">How many times this room has shifted.</param>
    /// <param name="open">Which sides have a door.</param>
    /// <param name="sign">Where the sign points.</param>
    public static RoomMap Build(RoomCoord coord, int seed, int epoch, bool[] open, Side? sign)
    {
        var solid = new bool[RoomMap.Columns * RoomMap.Rows];

        // Random is seeded with the address, so a room is always rebuilt exactly as it was.
        var random = new Random((int)Noise.Hash(seed, coord.X, coord.Y, epoch, 1));
        var style = (RoomStyle)random.Next((int)RoomStyle.Empty, (int)RoomStyle.Clutter + 1);
        switch (style)
        {
            case RoomStyle.Pillars:
                AddPillars(solid, random);
                break;
            case RoomStyle.Partitions:
                AddPartitions(solid, random);
                break;
            case RoomStyle.Cubicles:
                AddCubicles(solid, random);
                break;
            case RoomStyle.Clutter:
                AddClutter(solid, random);
                break;
        }

        ClearAisles(solid);
        AddOuterWalls(solid, open);
        FillPockets(solid);

        // The landmark ignores the epoch: when the walls move, the water cooler stays.
        var landmark = (Landmark)(Noise.Hash(seed, coord.X, coord.Y, 0, 2) % (uint)Enum.GetValues<Landmark>().Length);
        return new RoomMap(coord, solid, open, style, landmark, sign);
    }

    private static void AddPillars(bool[] solid, Random random)
    {
        var gap = random.Next(4, 7);
        for (var row = 3; row < RoomMap.Rows - 2; row += 4)
        {
            for (var column = 3; column < RoomMap.Columns - 2; column += gap)
            {
                Fill(solid, column, row, 1, 1);
            }
        }
    }

    private static void AddPartitions(bool[] solid, Random random)
    {
        for (var column = 4; column < RoomMap.Columns - 3; column += random.Next(4, 7))
        {
            // Each partition hangs from one of the long walls and leaves room to walk around it.
            var length = random.Next(3, 6);
            Fill(solid, column, random.Next(2) == 0 ? 1 : RoomMap.Rows - 1 - length, 1, length);
        }
    }

    private static void AddCubicles(bool[] solid, Random random)
    {
        foreach (var top in new[] { 2, 10 })
        {
            for (var column = 2; column < RoomMap.Columns - 6; column += 7)
            {
                if (random.Next(4) == 0)
                {
                    continue;
                }

                // Three walls; the fourth side stays open toward the aisle.
                var isUpper = top < RoomMap.Rows / 2;
                Fill(solid, column, top, 1, 4);
                Fill(solid, column + 5, top, 1, 4);
                Fill(solid, column, isUpper ? top : top + 3, 6, 1);
            }
        }
    }

    private static void AddClutter(bool[] solid, Random random)
    {
        for (var i = 0; i < 9; i++)
        {
            var isWide = random.Next(2) == 0;
            Fill(solid, random.Next(2, RoomMap.Columns - 6), random.Next(2, RoomMap.Rows - 5), isWide ? random.Next(2, 6) : 1, isWide ? 1 : random.Next(2, 5));
        }
    }

    private static void Fill(bool[] solid, int left, int top, int width, int height)
    {
        for (var row = top; row < Math.Min(RoomMap.Rows, top + height); row++)
        {
            for (var column = left; column < Math.Min(RoomMap.Columns, left + width); column++)
            {
                solid[row * RoomMap.Columns + column] = true;
            }
        }
    }

    private static void ClearAisles(bool[] solid)
    {
        for (var row = 0; row < RoomMap.Rows; row++)
        {
            for (var column = 0; column < RoomMap.Columns; column++)
            {
                var inRowAisle = row is >= RoomMap.DoorRow and < RoomMap.DoorRow + RoomMap.DoorCells;
                var inColumnAisle = column is >= RoomMap.DoorColumn and < RoomMap.DoorColumn + RoomMap.DoorCells;
                if (inRowAisle || inColumnAisle)
                {
                    solid[row * RoomMap.Columns + column] = false;
                }
            }
        }
    }

    private static void AddOuterWalls(bool[] solid, bool[] open)
    {
        for (var column = 0; column < RoomMap.Columns; column++)
        {
            var isDoor = column is >= RoomMap.DoorColumn and < RoomMap.DoorColumn + RoomMap.DoorCells;
            solid[column] = !(isDoor && open[(int)Side.North]);
            solid[(RoomMap.Rows - 1) * RoomMap.Columns + column] = !(isDoor && open[(int)Side.South]);
        }

        for (var row = 0; row < RoomMap.Rows; row++)
        {
            var isDoor = row is >= RoomMap.DoorRow and < RoomMap.DoorRow + RoomMap.DoorCells;
            solid[row * RoomMap.Columns] = !(isDoor && open[(int)Side.West]);
            solid[row * RoomMap.Columns + RoomMap.Columns - 1] = !(isDoor && open[(int)Side.East]);
        }
    }

    /// <summary>Flood fill from the middle: floor that the flood does not reach becomes wall.</summary>
    private static void FillPockets(bool[] solid)
    {
        var reached = new bool[solid.Length];
        var queue = new Queue<int>();
        var start = RoomMap.Rows / 2 * RoomMap.Columns + RoomMap.Columns / 2;
        reached[start] = true;
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var index = queue.Dequeue();
            var column = index % RoomMap.Columns;
            var row = index / RoomMap.Columns;
            foreach (var side in Sides.All)
            {
                var step = side.ToVector();
                var next = new Cell(column + (int)step.X, row + (int)step.Y);
                var nextIndex = next.Row * RoomMap.Columns + next.Column;
                if (RoomMap.Contains(next) && !solid[nextIndex] && !reached[nextIndex])
                {
                    reached[nextIndex] = true;
                    queue.Enqueue(nextIndex);
                }
            }
        }

        for (var i = 0; i < solid.Length; i++)
        {
            solid[i] |= !reached[i];
        }
    }
}

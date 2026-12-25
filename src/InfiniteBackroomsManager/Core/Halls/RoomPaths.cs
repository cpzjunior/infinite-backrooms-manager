using System;
using System.Collections.Generic;

namespace InfiniteBackroomsManager.Core.Halls;

/// <summary>
/// Shortest paths inside one room with a breadth-first search: it spreads from the goal like
/// water, so each cell learns its distance to it, and walking there means stepping to
/// any neighbor with a smaller number.
/// </summary>
public static class RoomPaths
{
    /// <summary>The next cell on the way to a goal, or null if there is no way (or no need to move).</summary>
    /// <param name="room">The room.</param>
    /// <param name="from">Where the walker is.</param>
    /// <param name="goal">Where it wants to go.</param>
    public static Cell? NextStep(RoomMap room, Cell from, Cell goal)
    {
        if (from == goal)
        {
            return null;
        }

        var visited = new bool[RoomMap.Columns * RoomMap.Rows];
        var queue = new Queue<Cell>();
        queue.Enqueue(goal);
        visited[IndexOf(goal)] = true;
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            foreach (var side in Sides.All)
            {
                var step = side.ToVector();
                var next = new Cell(cell.Column + (int)step.X, cell.Row + (int)step.Y);
                if (next == from)
                {
                    // The search runs backwards, so the cell that finds the walker is his next step.
                    return cell;
                }

                if (RoomMap.Contains(next) && !visited[IndexOf(next)] && !room.IsSolid(next))
                {
                    visited[IndexOf(next)] = true;
                    queue.Enqueue(next);
                }
            }
        }

        return null;
    }

    private static int IndexOf(Cell cell) => cell.Row * RoomMap.Columns + cell.Column;
}

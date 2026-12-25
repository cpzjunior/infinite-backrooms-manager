using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>
/// A maze that rebuilds itself every few seconds. Walk from one side to the exit on the other; every exit
/// leads to another maze, and the last one leads out.
/// </summary>
/// <remarks>
/// The walls stand between the cells, so a cell only has to know which of its sides are open. A random
/// spanning tree guarantees a way between any two cells, and a few extra openings make detours.
/// </remarks>
public sealed class MazeGame : Minigame
{
    /// <summary>Cells in a row.</summary>
    public const int Columns = 14;

    /// <summary>Rows of cells.</summary>
    public const int Rows = 7;

    /// <summary>Side of a cell, in room pixels.</summary>
    public const float CellSize = 84f;

    /// <summary>Exits to find.</summary>
    public const int Goal = 3;

    /// <summary>Seconds of notice before the walls change.</summary>
    public const float WarnSeconds = 1f;

    private const float BodyMargin = 24f;

    /// <summary>Top-left corner of the maze, in room pixels.</summary>
    public static readonly Vector2 Origin = new((RoomMap.Width - Columns * CellSize) / 2f, (RoomMap.Height - Rows * CellSize) / 2f + 8f);

    private readonly Random _random;
    private readonly int _level;
    private readonly bool[,] _openEast = new bool[Columns, Rows];
    private readonly bool[,] _openSouth = new bool[Columns, Rows];
    private bool _hasWarned;

    /// <summary>Builds the first maze.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the walls.</param>
    public MazeGame(int level, IEventBus events, int seed)
        : base(MinigameId.Maze, level == 0 ? 50f : 45f, CellCenter(0, Rows / 2), events)
    {
        _level = level;
        _random = new Random(seed);
        ExitRow = _random.Next(Rows);
        Build();
    }

    /// <summary>Exits found.</summary>
    public int Found { get; private set; }

    /// <summary>Column of the exit: it changes sides after each one.</summary>
    public int ExitColumn => Found % 2 == 0 ? Columns - 1 : 0;

    /// <summary>Row of the exit.</summary>
    public int ExitRow { get; private set; }

    /// <summary>Seconds until the walls change.</summary>
    public float ChangeLeft { get; private set; }

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Lost;

    /// <summary>Center of a cell, in room pixels.</summary>
    /// <param name="column">From the left.</param>
    /// <param name="row">From the top.</param>
    public static Vector2 CellCenter(int column, int row) => Origin + new Vector2(column + 0.5f, row + 0.5f) * CellSize;

    /// <summary>The cell under a point.</summary>
    /// <param name="point">In room pixels.</param>
    public static (int Column, int Row) CellAt(Vector2 point) => (
        Math.Clamp((int)((point.X - Origin.X) / CellSize), 0, Columns - 1),
        Math.Clamp((int)((point.Y - Origin.Y) / CellSize), 0, Rows - 1));

    /// <summary>Tells if there is no wall on a side of a cell.</summary>
    /// <param name="column">From the left.</param>
    /// <param name="row">From the top.</param>
    /// <param name="side">Which side.</param>
    public bool IsOpen(int column, int row, Side side) => side switch
    {
        Side.East => column < Columns - 1 && _openEast[column, row],
        Side.West => column > 0 && _openEast[column - 1, row],
        Side.South => row < Rows - 1 && _openSouth[column, row],
        _ => row > 0 && _openSouth[column, row - 1],
    };

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to)
    {
        var (column, row) = CellAt(start);
        var offset = to - CellCenter(column, row);
        const float free = CellSize / 2f - BodyMargin;
        var overX = MathF.Abs(offset.X) - free;
        var overY = MathF.Abs(offset.Y) - free;
        if (overX > 0f && !IsOpen(column, row, offset.X > 0f ? Side.East : Side.West))
        {
            offset.X = MathF.Sign(offset.X) * free;
            overX = 0f;
        }

        if (overY > 0f && !IsOpen(column, row, offset.Y > 0f ? Side.South : Side.North))
        {
            offset.Y = MathF.Sign(offset.Y) * free;
            overY = 0f;
        }

        // Both sides open, but there is a post in the corner: slide around it.
        if (overX > 0f && overY > 0f)
        {
            if (overX < overY)
            {
                offset.X = MathF.Sign(offset.X) * free;
            }
            else
            {
                offset.Y = MathF.Sign(offset.Y) * free;
            }
        }

        return CellCenter(column, row) + offset;
    }

    /// <inheritdoc />
    protected override bool Stamp()
    {
        Announce(MinigameMoment.StampMissed, Position);
        return false;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        ChangeLeft -= dt;
        if (ChangeLeft <= WarnSeconds && !_hasWarned)
        {
            _hasWarned = true;
            Announce(MinigameMoment.WallsWarn, Position);
        }

        if (ChangeLeft <= 0f)
        {
            Build();

            // A new wall never lands on top of the manager.
            Position = Constrain(Position, Position);
            Announce(MinigameMoment.WallsMoved, Position);
        }

        if (CellAt(Position) != (ExitColumn, ExitRow) || Vector2.Distance(Position, CellCenter(ExitColumn, ExitRow)) > CellSize * 0.42f)
        {
            return;
        }

        Announce(MinigameMoment.Answered, Position);
        Found++;
        if (Found >= Goal)
        {
            Outcome = MinigameOutcome.Won;
            return;
        }

        ExitRow = _random.Next(Rows);
        Build();
    }

    /// <summary>Builds the walls again: a random walk that visits every cell, plus some shortcuts.</summary>
    private void Build()
    {
        Array.Clear(_openEast);
        Array.Clear(_openSouth);
        ChangeLeft = _level == 0 ? 7f : 5.5f;
        _hasWarned = false;

        var visited = new bool[Columns, Rows];
        var path = new Stack<(int Column, int Row)>();
        path.Push((_random.Next(Columns), _random.Next(Rows)));
        visited[path.Peek().Column, path.Peek().Row] = true;
        var steps = new (int Dx, int Dy)[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        while (path.Count > 0)
        {
            var (column, row) = path.Peek();
            var options = steps
                .Select(step => (Column: column + step.Dx, Row: row + step.Dy))
                .Where(cell => cell.Column >= 0 && cell.Column < Columns && cell.Row >= 0 && cell.Row < Rows && !visited[cell.Column, cell.Row])
                .ToArray();
            if (options.Length == 0)
            {
                path.Pop();
                continue;
            }

            var next = options[_random.Next(options.Length)];
            Open(column, row, next.Column, next.Row);
            visited[next.Column, next.Row] = true;
            path.Push(next);
        }

        for (var i = 0; i < (_level == 0 ? 26 : 18); i++)
        {
            var column = _random.Next(Columns - 1);
            var row = _random.Next(Rows - 1);
            Open(column, row, column + (i % 2), row + 1 - (i % 2));
        }
    }

    private void Open(int column, int row, int toColumn, int toRow)
    {
        if (column != toColumn)
        {
            _openEast[Math.Min(column, toColumn), row] = true;
        }
        else
        {
            _openSouth[column, Math.Min(row, toRow)] = true;
        }
    }
}

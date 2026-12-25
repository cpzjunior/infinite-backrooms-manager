using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>A flame with feet, eyes and ambition.</summary>
public sealed class Flame
{
    internal Flame(int column, int row, float nextSpread)
    {
        Column = column;
        Row = row;
        NextSpread = nextSpread;
    }

    /// <summary>Column of its spot, from the left.</summary>
    public int Column { get; }

    /// <summary>Row of its spot, from the top.</summary>
    public int Row { get; }

    /// <summary>Center, in room pixels.</summary>
    public Vector2 Position => FireGame.SpotCenter(Column, Row);

    /// <summary>Seconds since it was born.</summary>
    public float Age { get; internal set; }

    internal float NextSpread { get; set; }
}

/// <summary>
/// The room is on fire and every flame lights another one next to it. The stamp puts out all the flames it
/// reaches. Too many at once burn the room down; holding out until the firemen arrive wins.
/// </summary>
public sealed class FireGame : Minigame
{
    /// <summary>Flames that burn the room down.</summary>
    public const int Limit = 30;

    /// <summary>Spots in a row.</summary>
    public const int Columns = 15;

    /// <summary>Rows of spots.</summary>
    public const int Rows = 7;

    private const float SpotSize = 78f;
    private const float HotDistance = 40f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<Flame> _flames = new();
    private float _nextSpark = 3f;

    /// <summary>Lights the room.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the flames.</param>
    public FireGame(int level, IEventBus events, int seed)
        : base(MinigameId.Fire, 30f, new Vector2(RoomMap.Width / 2f, RoomMap.Height / 2f), events)
    {
        _level = level;
        _random = new Random(seed);
        for (var i = 0; i < 4 + level * 2; i++)
        {
            Spark();
        }
    }

    /// <summary>All flames.</summary>
    public IReadOnlyList<Flame> Flames => _flames;

    /// <summary>Flames put out.</summary>
    public int Stamped { get; private set; }

    /// <summary>How close the room is to burning down, from 0 to 1.</summary>
    public float Danger => Math.Clamp(_flames.Count / (float)Limit, 0f, 1f);

    /// <summary>True while the manager walks on hot carpet, which slows him down.</summary>
    public bool IsHot { get; private set; }

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Won;

    /// <inheritdoc />
    protected override float Speed => IsHot ? 200f : 340f;

    /// <summary>Center of a spot, in room pixels.</summary>
    /// <param name="column">From the left.</param>
    /// <param name="row">From the top.</param>
    public static Vector2 SpotCenter(int column, int row) => new(
        RoomMap.Width / 2f + (column - (Columns - 1) / 2f) * SpotSize,
        RoomMap.Height / 2f + 8f + (row - (Rows - 1) / 2f) * SpotSize);

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to) => InsideRoom(to);

    /// <inheritdoc />
    protected override bool Stamp()
    {
        var hits = _flames.Where(flame => Vector2.Distance(flame.Position, Position) <= StampRadius).ToArray();
        foreach (var flame in hits)
        {
            _flames.Remove(flame);
            Stamped++;
        }

        Announce(hits.Length > 0 ? MinigameMoment.StampHit : MinigameMoment.StampMissed, hits.Length > 0 ? hits[0].Position : Position);
        return hits.Length > 0;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        var progress = 1f - TimeLeft / TotalSeconds;
        _nextSpark -= dt;
        if (_nextSpark <= 0f)
        {
            // There is always a new fire at the other end of the room.
            _nextSpark = (_level == 0 ? 2f : 1.6f) - progress * 0.8f;
            Spark();
        }

        foreach (var flame in _flames.ToArray())
        {
            flame.Age += dt;
            flame.NextSpread -= dt;
            if (flame.NextSpread <= 0f)
            {
                flame.NextSpread = SpreadSeconds();
                Spread(flame);
            }
        }

        IsHot = _flames.Any(flame => Vector2.Distance(flame.Position, Position) < HotDistance);
        if (_flames.Count >= Limit)
        {
            Outcome = MinigameOutcome.Lost;
        }
    }

    private float SpreadSeconds() => (_level == 0 ? 2.5f : 1.75f) * (0.75f + (float)_random.NextDouble() * 0.5f);

    private void Spread(Flame flame)
    {
        var (dx, dy) = _random.Next(4) switch
        {
            0 => (1, 0),
            1 => (-1, 0),
            2 => (0, 1),
            _ => (0, -1),
        };
        Light(flame.Column + dx, flame.Row + dy);
    }

    private void Spark()
    {
        // Far from the manager, so that there is always a reason to run.
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var column = _random.Next(Columns);
            var row = _random.Next(Rows);
            if (Vector2.Distance(SpotCenter(column, row), Position) > 260f && Light(column, row))
            {
                return;
            }
        }
    }

    private bool Light(int column, int row)
    {
        if (column < 0 || column >= Columns || row < 0 || row >= Rows || _flames.Any(flame => flame.Column == column && flame.Row == row))
        {
            return false;
        }

        _flames.Add(new Flame(column, row, SpreadSeconds()));
        return true;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>A wall across the hallway, with one gap.</summary>
public sealed class HallwayWall
{
    internal HallwayWall(float x, float gap)
    {
        X = x;
        Gap = gap;
    }

    /// <summary>Left edge of the wall.</summary>
    public float X { get; }

    /// <summary>Center of the gap, from the top.</summary>
    public float Gap { get; internal set; }
}

/// <summary>A moth that flies up and down between two walls.</summary>
public sealed class HallwayMoth
{
    internal HallwayMoth(Vector2 position, float speed)
    {
        Position = position;
        Speed = speed;
    }

    /// <summary>Where it is.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>True after a stamp.</summary>
    public bool IsStamped { get; internal set; }

    internal float Speed { get; set; }
}

/// <summary>
/// A long hallway with something at the far end. Walking in is easy. Picking the thing up wakes the
/// dark, moves the walls, and then the way out is a race.
/// </summary>
public sealed class HallwayGame : Minigame
{
    /// <summary>Length of the hallway.</summary>
    public const float Length = 3560f;

    /// <summary>Height of the hallway.</summary>
    public const float Height = RoomMap.Height;

    /// <summary>Thickness of a wall.</summary>
    public const float WallWidth = 46f;

    /// <summary>Height of a gap.</summary>
    public const float GapHeight = 150f;

    /// <summary>The exit is everything left of this line.</summary>
    public const float ExitX = 90f;

    private const float Body = 14f;
    private const float Border = 40f;
    private const float FirstWall = 520f;
    private const float WallSpacing = 400f;
    private const float PickUpDistance = 46f;
    private const float BumpDistance = 32f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<HallwayWall> _walls = new();
    private readonly List<HallwayMoth> _moths = new();
    private readonly List<Vector2> _objects = new();
    private float _stumble;
    private float _safe;

    /// <summary>Builds the hallway.</summary>
    /// <param name="level">Difficulty: 0 (one object) or 1 (two).</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the walls.</param>
    public HallwayGame(int level, IEventBus events, int seed)
        : base(MinigameId.Hallway, 40f, new Vector2(150f, Height / 2f), events)
    {
        _level = level;
        _random = new Random(seed);
        for (var x = FirstWall; x < Length - 420f; x += WallSpacing)
        {
            _walls.Add(new HallwayWall(x, RandomGap()));
            var speed = (level == 0 ? 130f : 190f) * (_random.Next(2) == 0 ? 1f : -1f);
            _moths.Add(new HallwayMoth(new Vector2(x + 220f, 120f + _random.Next(400)), speed));
        }

        _objects.Add(new Vector2(Length - 130f, level == 0 ? Height / 2f : 130f));
        if (level > 0)
        {
            _objects.Add(new Vector2(Length - 130f, Height - 130f));
        }

        TotalObjects = _objects.Count;
        DarkX = Length + 260f;
    }

    /// <summary>Walls, from the exit to the far end.</summary>
    public IReadOnlyList<HallwayWall> Walls => _walls;

    /// <summary>Moths.</summary>
    public IReadOnlyList<HallwayMoth> Moths => _moths;

    /// <summary>Objects not picked up yet.</summary>
    public IReadOnlyList<Vector2> Objects => _objects;

    /// <summary>Objects at the start.</summary>
    public int TotalObjects { get; }

    /// <summary>Left edge of the dark. Everything right of it is gone.</summary>
    public float DarkX { get; private set; }

    /// <summary>True once the dark is moving.</summary>
    public bool IsDarkAwake { get; private set; }

    /// <summary>True while the manager stumbles after a bump.</summary>
    public bool IsStumbling => _stumble > 0f;

    /// <inheritdoc />
    protected override float Speed => IsStumbling ? 70f : 340f;

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Lost;

    /// <summary>True if a body at this point would touch a wall.</summary>
    /// <param name="point">Center of the body.</param>
    public bool Overlaps(Vector2 point) => _walls.Any(wall =>
        point.X + Body > wall.X && point.X - Body < wall.X + WallWidth && MathF.Abs(point.Y - wall.Gap) > GapHeight / 2f - Body);

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to)
    {
        to = Vector2.Clamp(to, new Vector2(Border), new Vector2(Length - Border, Height - Border));

        // One axis at a time, so that walking diagonally into a wall slides along it.
        var result = start;
        if (!Overlaps(start with { X = to.X }))
        {
            result.X = to.X;
        }

        return Overlaps(result with { Y = to.Y }) ? result : result with { Y = to.Y };
    }

    /// <inheritdoc />
    protected override bool Stamp()
    {
        var hit = false;
        foreach (var moth in _moths.Where(moth => !moth.IsStamped && Vector2.Distance(moth.Position, Position) <= StampRadius))
        {
            moth.IsStamped = true;
            hit = true;
            Announce(MinigameMoment.StampHit, moth.Position);
        }

        if (!hit)
        {
            Announce(MinigameMoment.StampMissed, Position);
        }

        return hit;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        _stumble -= dt;
        _safe -= dt;
        MoveMoths(dt);
        PickUp();
        if (!IsDarkAwake)
        {
            return;
        }

        // The dark never falls far behind: a perfect run is still a close one.
        var speed = _level == 0 ? 270f : 266f;
        DarkX = MathF.Min(DarkX - speed * dt, Position.X + 620f);
        if (DarkX <= Position.X)
        {
            Outcome = MinigameOutcome.Lost;
        }
        else if (_objects.Count == 0 && Position.X <= ExitX)
        {
            Outcome = MinigameOutcome.Won;
        }
    }

    private void MoveMoths(float dt)
    {
        foreach (var moth in _moths.Where(moth => !moth.IsStamped))
        {
            var y = moth.Position.Y + moth.Speed * dt;
            if (y is < 80f or > Height - 80f)
            {
                moth.Speed = -moth.Speed;
                y = Math.Clamp(y, 80f, Height - 80f);
            }

            moth.Position = moth.Position with { Y = y };
            if (_safe <= 0f && Vector2.Distance(moth.Position, Position) < BumpDistance)
            {
                _stumble = 0.55f;
                _safe = 1.4f;
                Announce(MinigameMoment.Bumped, Position);
            }
        }
    }

    private void PickUp()
    {
        for (var i = _objects.Count - 1; i >= 0; i--)
        {
            if (Vector2.Distance(_objects[i], Position) <= PickUpDistance)
            {
                Announce(MinigameMoment.PickedUp, _objects[i]);
                _objects.RemoveAt(i);
                if (!IsDarkAwake)
                {
                    WakeTheDark();
                }
            }
        }
    }

    private void WakeTheDark()
    {
        IsDarkAwake = true;

        // The way back is not the way in. Only walls out of sight move: nobody sees it happen.
        foreach (var wall in _walls.Where(wall => wall.X < Position.X - 760f))
        {
            wall.Gap = RandomGap();
        }

        Announce(MinigameMoment.DarkAwakes, Position);
    }

    private float RandomGap() => Border + GapHeight / 2f + (float)_random.NextDouble() * (Height - 2f * Border - GapHeight);
}

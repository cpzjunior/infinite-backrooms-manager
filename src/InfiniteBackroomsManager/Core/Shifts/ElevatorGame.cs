using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>What is wrong with a passenger.</summary>
public enum Oddity
{
    /// <summary>Nothing: a person.</summary>
    None,

    /// <summary>One eye, and big.</summary>
    OneEye,

    /// <summary>The head floats above the neck.</summary>
    LooseHead,

    /// <summary>Tentacles instead of legs.</summary>
    Tentacles,

    /// <summary>A mouth with too many teeth.</summary>
    Teeth,
}

/// <summary>Somebody, or something, that left the elevator.</summary>
public sealed class Passenger
{
    internal Passenger(Vector2 position, Oddity oddity, int look, float speed)
    {
        Position = position;
        Oddity = oddity;
        Look = look;
        Speed = speed;
    }

    /// <summary>Where it is.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>What is wrong with it.</summary>
    public Oddity Oddity { get; }

    /// <summary>True for a person.</summary>
    public bool IsHuman => Oddity == Oddity.None;

    /// <summary>Number that decides clothes and hair.</summary>
    public int Look { get; }

    /// <summary>True after the stamp.</summary>
    public bool IsStamped { get; internal set; }

    /// <summary>Seconds since the stamp.</summary>
    public float Age { get; internal set; }

    internal float Speed { get; }
}

/// <summary>
/// Three elevators and a stream of employees, some of which are not employees. Stamp them before they
/// leave at the bottom, and leave the people alone. Three mistakes lose.
/// </summary>
public sealed class ElevatorGame : Minigame
{
    /// <summary>Elevators, from left to right.</summary>
    public const int Elevators = 3;

    /// <summary>Line at which passengers leave the room.</summary>
    public const float ExitY = 620f;

    private const float GoneSeconds = 0.9f;
    private const float LastCall = 5f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<Passenger> _passengers = new();
    private readonly float[] _doors = new float[Elevators];
    private float _next = 0.3f;
    private int _lastDoor = -1;
    private int _sinceMonster;

    /// <summary>Calls the elevators.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the passengers.</param>
    public ElevatorGame(int level, IEventBus events, int seed)
        : base(MinigameId.Elevator, 34f, new Vector2(RoomMap.Width / 2f, 380f), events)
    {
        _level = level;
        _random = new Random(seed);
    }

    /// <summary>Everybody in the room.</summary>
    public IReadOnlyList<Passenger> Passengers => _passengers;

    /// <summary>The passenger the stamp would hit, if any.</summary>
    public Passenger? Target => _passengers
        .Where(passenger => !passenger.IsStamped && Vector2.Distance(passenger.Position, Position) <= StampRadius)
        .MinBy(passenger => Vector2.Distance(passenger.Position, Position));

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Won;

    /// <summary>Horizontal center of an elevator.</summary>
    /// <param name="index">From 0.</param>
    /// <returns>Its X.</returns>
    public static float DoorX(int index) => 280f + index * 360f;

    /// <summary>How open a door is, from 0 to 1.</summary>
    /// <param name="index">From 0.</param>
    /// <returns>1 when fully open.</returns>
    public float DoorOpening(int index) => Math.Clamp(_doors[index] * 3f, 0f, 1f);

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to)
    {
        var inside = InsideRoom(to);
        return inside with { Y = MathF.Max(120f, inside.Y) };
    }

    /// <inheritdoc />
    protected override bool Stamp()
    {
        if (Target is not { } passenger)
        {
            Announce(MinigameMoment.StampMissed, Position);
            return false;
        }

        passenger.IsStamped = true;
        if (passenger.IsHuman)
        {
            AddMistake(MinigameMoment.WrongObject, passenger.Position);
        }
        else
        {
            Announce(MinigameMoment.StampHit, passenger.Position);
        }

        return true;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        for (var i = 0; i < Elevators; i++)
        {
            _doors[i] -= dt;
        }

        _next -= dt;
        if (_next <= 0f && TimeLeft > LastCall)
        {
            Arrive();
        }

        for (var i = _passengers.Count - 1; i >= 0; i--)
        {
            var passenger = _passengers[i];
            if (passenger.IsStamped)
            {
                passenger.Age += dt;
                if (passenger.Age >= GoneSeconds)
                {
                    _passengers.RemoveAt(i);
                }

                continue;
            }

            passenger.Position += new Vector2(0f, passenger.Speed * dt);
            if (passenger.Position.Y >= ExitY)
            {
                _passengers.RemoveAt(i);
                if (!passenger.IsHuman)
                {
                    AddMistake(MinigameMoment.Escaped, passenger.Position);
                }
            }
        }

        if (Outcome == MinigameOutcome.Playing && TimeLeft <= LastCall && _passengers.Count == 0)
        {
            Outcome = MinigameOutcome.Won;
        }
    }

    private void Arrive()
    {
        var progress = 1f - TimeLeft / TotalSeconds;
        _next = _level == 0 ? 1.7f - progress * 0.6f : 1.25f - progress * 0.4f;

        // Never the same elevator twice, so nobody covers anybody.
        int door;
        do
        {
            door = _random.Next(Elevators);
        }
        while (door == _lastDoor);

        _lastDoor = door;
        _doors[door] = 1.1f;

        // Half of them are wrong, and never more than two people in a row: waiting is boring.
        var isMonster = _sinceMonster >= 2 || _random.Next(2) == 0;
        _sinceMonster = isMonster ? 0 : _sinceMonster + 1;
        var oddity = isMonster ? (Oddity)_random.Next((int)Oddity.OneEye, (int)Oddity.Teeth + 1) : Oddity.None;
        var speed = (_level == 0 ? 105f : 135f) + progress * 40f;
        _passengers.Add(new Passenger(new Vector2(DoorX(door) + _random.Next(-30, 31), 70f), oddity, _random.Next(1000), speed));
        Announce(MinigameMoment.RoundStarts, new Vector2(DoorX(door), 60f));
    }
}

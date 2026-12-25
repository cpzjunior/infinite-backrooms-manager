using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>A creature that wants the mug.</summary>
public sealed class Invader
{
    internal Invader(EntityKind kind, Side door, float speed)
    {
        Kind = kind;
        Door = door;
        Speed = speed;
        Position = InvasionGame.DoorOf(door);
        StampsLeft = kind == EntityKind.Rearranger ? 2 : 1;
    }

    /// <summary>Which creature.</summary>
    public EntityKind Kind { get; }

    /// <summary>Where it is.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>True while it runs away with the mug.</summary>
    public bool HasMug { get; internal set; }

    /// <summary>True after the last stamp: it flies out of the room and can do no harm.</summary>
    public bool IsFlying { get; internal set; }

    /// <summary>Stamps it still takes. The Rearranger is made of steel.</summary>
    public int StampsLeft { get; internal set; }

    /// <summary>Seconds it still needs to recover from a stamp.</summary>
    public float Dizzy { get; internal set; }

    /// <summary>Seconds since it came in.</summary>
    public float Age { get; internal set; }

    internal Side Door { get; set; }

    internal float Speed { get; }

    internal Vector2 Push { get; set; }
}

/// <summary>
/// Creatures come in through four doors and want the only thing in the room: a living mug. The mug is
/// scared and runs from whatever is closest, so standing still next to it does not work. Taking it is
/// not enough, they must carry it out, so a mistake can still be put right for a few seconds.
/// </summary>
public sealed class InvasionGame : Minigame
{
    /// <summary>Where the mug stands at the start.</summary>
    public static readonly Vector2 Middle = new(RoomMap.Width / 2f, RoomMap.Height / 2f);

    private const float Margin = 56f;
    private const float GrabDistance = 26f;
    private const float FearDistance = 260f;
    private const float FlySeconds = 0.8f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<Invader> _invaders = new();
    private float _nextInvader = 0.4f;
    private Side _lastDoor;

    /// <summary>Opens the doors.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the invasion.</param>
    public InvasionGame(int level, IEventBus events, int seed)
        : base(MinigameId.Invasion, 35f, Middle + new Vector2(0f, 90f), events)
    {
        _level = level;
        _random = new Random(seed);
        Mug = Middle;
    }

    /// <summary>Creatures in the room.</summary>
    public IReadOnlyList<Invader> Invaders => _invaders;

    /// <summary>Where the mug is.</summary>
    public Vector2 Mug { get; private set; }

    /// <summary>Creatures sent back.</summary>
    public int Stamped { get; private set; }

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Won;

    /// <summary>The middle of a doorway.</summary>
    /// <param name="side">Which door.</param>
    public static Vector2 DoorOf(Side side) => Middle + side.ToVector() * Middle;

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to) =>
        Vector2.Clamp(to, new Vector2(Margin), new Vector2(RoomMap.Width - Margin, RoomMap.Height - Margin));

    /// <inheritdoc />
    protected override bool Stamp()
    {
        var hits = _invaders.Where(invader => !invader.IsFlying && Vector2.Distance(invader.Position, Position) <= StampRadius).ToArray();
        foreach (var invader in hits)
        {
            var away = invader.Position - Position;
            away = away.Length() < 1f ? new Vector2(0f, -1f) : Vector2.Normalize(away);
            invader.StampsLeft--;
            if (invader.HasMug)
            {
                invader.HasMug = false;
                Announce(MinigameMoment.MugFreed, Mug);
            }

            if (invader.StampsLeft <= 0)
            {
                invader.IsFlying = true;
                invader.Age = 0f;
                invader.Push = away * 900f;
                Stamped++;
            }
            else
            {
                invader.Dizzy = 0.7f;
                invader.Push = away * 420f;
            }

            Announce(MinigameMoment.StampHit, invader.Position);
        }

        if (hits.Length == 0)
        {
            Announce(MinigameMoment.StampMissed, Position);
        }

        return hits.Length > 0;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        _nextInvader -= dt;
        if (_nextInvader <= 0f)
        {
            // The pressure grows until the last second.
            var progress = 1f - TimeLeft / TotalSeconds;
            _nextInvader = float.Lerp(_level == 0 ? 1.7f : 1.15f, _level == 0 ? 0.8f : 0.45f, progress);
            Send(progress);
        }

        ScareTheMug(dt);
        foreach (var invader in _invaders)
        {
            Move(invader, dt);
        }

        _invaders.RemoveAll(invader => invader.IsFlying && invader.Age > FlySeconds);
    }

    /// <summary>The mug hops away from the closest creature, often straight toward another one.</summary>
    private void ScareTheMug(float dt)
    {
        var closest = _invaders.Where(invader => !invader.IsFlying).MinBy(invader => Vector2.Distance(invader.Position, Mug));
        if (closest is null || closest.HasMug || Vector2.Distance(closest.Position, Mug) > FearDistance)
        {
            return;
        }

        var away = Mug - closest.Position;
        away = away.Length() < 1f ? new Vector2(1f, 0f) : Vector2.Normalize(away);
        var margin = new Vector2(150f, 110f);
        Mug = Vector2.Clamp(Mug + away * (_level == 0 ? 80f : 110f) * dt, margin, new Vector2(RoomMap.Width, RoomMap.Height) - margin);
    }

    private void Send(float progress)
    {
        // Any door but the last one: running to the other side is the game.
        Side door;
        do
        {
            door = (Side)_random.Next(4);
        }
        while (door == _lastDoor);

        _lastDoor = door;
        var dice = _random.NextDouble();
        var kind = progress < 0.15f || dice < 0.45
            ? EntityKind.Gnawer
            : dice < 0.8 || (_level == 0 && progress < 0.5f) ? EntityKind.Borrower : EntityKind.Rearranger;
        var speed = kind switch
        {
            EntityKind.Gnawer => 135f,
            EntityKind.Borrower => 200f,
            _ => 115f,
        };
        _invaders.Add(new Invader(kind, door, speed * (_level == 0 ? 1f : 1.2f)));
    }

    private void Move(Invader invader, float dt)
    {
        invader.Age += dt;
        invader.Position += invader.Push * dt;
        invader.Push *= MathF.Exp(-4f * dt);
        invader.Dizzy -= dt;
        if (invader.IsFlying || invader.Dizzy > 0f)
        {
            return;
        }

        if (invader.HasMug)
        {
            var door = DoorOf(invader.Door);
            invader.Position = Approach(invader.Position, door, (_level == 0 ? 150f : 215f) * dt);
            Mug = invader.Position;
            if (Vector2.Distance(invader.Position, door) < 4f)
            {
                Outcome = MinigameOutcome.Lost;
            }

            return;
        }

        var toMug = Mug - invader.Position;
        var distance = toMug.Length();
        var step = Approach(invader.Position, Mug, invader.Speed * dt);
        if (invader.Kind == EntityKind.Borrower && distance > 110f)
        {
            // It staggers from side to side, which makes it harder to meet halfway.
            var across = new Vector2(-toMug.Y, toMug.X) / distance;
            step += across * MathF.Cos(invader.Age * 5f) * 190f * dt;
        }

        invader.Position = step;
        if (distance <= GrabDistance && _invaders.All(other => !other.HasMug))
        {
            invader.HasMug = true;

            // Out by the door farthest from the manager: they are creatures, not idiots.
            invader.Door = Sides.All.MaxBy(side => Vector2.Distance(DoorOf(side), Position) - Vector2.Distance(DoorOf(side), invader.Position) * 0.5f);
            Announce(MinigameMoment.MugTaken, Mug);
        }
    }

    private static Vector2 Approach(Vector2 from, Vector2 to, float step)
    {
        var delta = to - from;
        var distance = delta.Length();
        return distance <= step ? to : from + delta / distance * step;
    }
}

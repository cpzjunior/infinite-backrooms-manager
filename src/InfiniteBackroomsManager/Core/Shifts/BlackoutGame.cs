using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>Something in the dark that only moves when it is not lit.</summary>
public sealed class Lurker
{
    internal Lurker(Vector2 position) => Position = position;

    /// <summary>Where it is.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>True while the flashlight is on it.</summary>
    public bool IsLit { get; internal set; }

    /// <summary>True after the stamp: it flies off and does no harm.</summary>
    public bool IsFlying { get; internal set; }

    /// <summary>Seconds since it was stamped.</summary>
    public float Age { get; internal set; }

    /// <summary>Seconds until it dares to move after the light leaves it.</summary>
    internal float Fright { get; set; }
}

/// <summary>
/// The lights are out. The flashlight points where the manager looks; what is lit freezes and what is not
/// comes closer. One touch is enough to lose, and holding out until the lights come back wins.
/// </summary>
public sealed class BlackoutGame : Minigame
{
    /// <summary>Reach of the flashlight, in pixels.</summary>
    public const float LightRange = 430f;

    /// <summary>Half of the opening of the light, in radians.</summary>
    public const float LightHalfAngle = 0.5f;

    /// <summary>Distance at which something touches the manager.</summary>
    public const float TouchDistance = 40f;

    private const float FlySeconds = 0.9f;
    private const float SpawnDistance = 380f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<Lurker> _lurkers = new();
    private float _nextSpawn = 0.4f;

    /// <summary>Turns the lights off.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the things in the dark.</param>
    public BlackoutGame(int level, IEventBus events, int seed)
        : base(MinigameId.Blackout, 28f, new Vector2(RoomMap.Width / 2f, RoomMap.Height / 2f), events)
    {
        _level = level;
        _random = new Random(seed);
    }

    /// <summary>Everything in the dark.</summary>
    public IReadOnlyList<Lurker> Lurkers => _lurkers;

    /// <summary>Things sent away.</summary>
    public int Stamped { get; private set; }

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Won;

    /// <summary>Tells if the flashlight reaches a point.</summary>
    /// <param name="point">The point.</param>
    /// <returns>True if it is lit.</returns>
    public bool IsLit(Vector2 point)
    {
        var delta = point - Position;
        var distance = delta.Length();
        return distance < LightRange
            && (distance < 1f || Vector2.Dot(delta / distance, Facing) > MathF.Cos(LightHalfAngle));
    }

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to) => InsideRoom(to);

    /// <inheritdoc />
    protected override bool Stamp()
    {
        var hits = _lurkers.Where(lurker => !lurker.IsFlying && Vector2.Distance(lurker.Position, Position) <= StampRadius).ToArray();
        foreach (var lurker in hits)
        {
            lurker.IsFlying = true;
            Stamped++;
            Announce(MinigameMoment.StampHit, lurker.Position);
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
        var progress = 1f - TimeLeft / TotalSeconds;
        _nextSpawn -= dt;
        if (_nextSpawn <= 0f)
        {
            _nextSpawn = _level == 0 ? 2.4f - progress * 0.9f : 1.6f - progress * 0.7f;
            Spawn();
        }

        // Slower than the manager, but they come from every side and cut the corners.
        var speed = (_level == 0 ? 135f : 165f) + progress * 55f;
        for (var i = _lurkers.Count - 1; i >= 0; i--)
        {
            var lurker = _lurkers[i];
            if (lurker.IsFlying)
            {
                lurker.Age += dt;
                if (lurker.Age >= FlySeconds)
                {
                    _lurkers.RemoveAt(i);
                }

                continue;
            }

            lurker.IsLit = IsLit(lurker.Position);
            lurker.Fright = lurker.IsLit ? 0.3f : lurker.Fright - dt;
            var delta = Position - lurker.Position;
            if (lurker.Fright <= 0f)
            {
                lurker.Position += delta / MathF.Max(1f, delta.Length()) * speed * dt;
            }

            // What is lit is frozen stiff, and cannot hurt anybody.
            if (lurker.Fright <= 0f && delta.Length() < TouchDistance)
            {
                Announce(MinigameMoment.Bumped, Position);
                Outcome = MinigameOutcome.Lost;
                return;
            }
        }
    }

    private void Spawn()
    {
        // Always from the dark and never close: every loss must be the fault of the player.
        for (var attempt = 0; attempt < 30; attempt++)
        {
            var point = InsideRoom(new Vector2(_random.Next((int)RoomMap.Width), _random.Next((int)RoomMap.Height)), 60f);
            if (Vector2.Distance(point, Position) > SpawnDistance && !IsLit(point))
            {
                _lurkers.Add(new Lurker(point));
                return;
            }
        }
    }
}

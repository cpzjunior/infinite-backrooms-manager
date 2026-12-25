using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>What a wild chair is doing.</summary>
public enum ChairMood
{
    /// <summary>It rolls in and looks for the manager.</summary>
    Aiming,

    /// <summary>It charges in a straight line.</summary>
    Charging,

    /// <summary>It hit a wall and sees stars.</summary>
    Dizzy,

    /// <summary>It is in pieces.</summary>
    Broken,
}

/// <summary>An office chair with a bad temper.</summary>
public sealed class WildChair
{
    internal WildChair(Vector2 position) => Position = position;

    /// <summary>Where it is.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>What it is doing.</summary>
    public ChairMood Mood { get; internal set; }

    /// <summary>Where it charges.</summary>
    public Vector2 Direction { get; internal set; }

    /// <summary>Seconds until the mood changes.</summary>
    public float MoodLeft { get; internal set; }
}

/// <summary>
/// Office chairs charge at the manager. They cannot turn, so the trick is to stand where one chair
/// is in the way of the other. A dizzy chair can also be stamped.
/// </summary>
public sealed class ChairsGame : Minigame
{
    /// <summary>Distance at which two chairs crash.</summary>
    public const float CrashDistance = 62f;

    /// <summary>Seconds a chair aims before it charges.</summary>
    public const float AimSeconds = 0.95f;

    private const float HitDistance = 46f;
    private const float SafeSeconds = 1.3f;
    private const float DizzySeconds = 1.5f;
    private const float BrokenSeconds = 0.8f;
    private const float Margin = 86f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<WildChair> _chairs = new();
    private float _nextChair;

    /// <summary>Lets the chairs in.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the chairs.</param>
    public ChairsGame(int level, IEventBus events, int seed)
        : base(MinigameId.Chairs, 40f, new Vector2(RoomMap.Width / 2f, RoomMap.Height / 2f), events)
    {
        _level = level;
        _random = new Random(seed);
        Goal = level == 0 ? 9 : 13;
    }

    /// <summary>Chairs to break.</summary>
    public int Goal { get; }

    /// <summary>Chairs broken.</summary>
    public int Broken { get; private set; }

    /// <summary>All chairs.</summary>
    public IReadOnlyList<WildChair> Chairs => _chairs;

    /// <summary>Seconds in which nothing can hurt the manager, after a hit.</summary>
    public float SafeLeft { get; private set; }

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Lost;

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to) => InsideRoom(to);

    /// <inheritdoc />
    protected override bool Stamp()
    {
        var chair = _chairs
            .Where(chair => chair.Mood == ChairMood.Dizzy && Vector2.Distance(chair.Position, Position) <= StampRadius)
            .MinBy(chair => Vector2.Distance(chair.Position, Position));
        if (chair is null)
        {
            Announce(MinigameMoment.StampMissed, Position);
            return false;
        }

        Announce(MinigameMoment.StampHit, chair.Position);
        Break(chair);
        return true;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        SafeLeft -= dt;
        _nextChair -= dt;
        if (_nextChair <= 0f && _chairs.Count(chair => chair.Mood != ChairMood.Broken) < 3 + _level)
        {
            _nextChair = 0.55f;
            var side = _random.Next(4);
            var along = (float)_random.NextDouble();
            var door = side < 2
                ? new Vector2(side == 0 ? Margin : RoomMap.Width - Margin, 100f + along * (RoomMap.Height - 200f))
                : new Vector2(120f + along * (RoomMap.Width - 240f), side == 2 ? Margin : RoomMap.Height - Margin);
            _chairs.Add(new WildChair(door) { MoodLeft = AimSeconds + along * 0.5f });
        }

        foreach (var chair in _chairs)
        {
            Move(chair, dt);
        }

        Collide();
        _chairs.RemoveAll(chair => chair.Mood == ChairMood.Broken && chair.MoodLeft <= 0f);
    }

    private void Move(WildChair chair, float dt)
    {
        chair.MoodLeft -= dt;
        switch (chair.Mood)
        {
            case ChairMood.Aiming:
                // The aim locks a moment before the charge: that moment is the time to step aside.
                if (chair.MoodLeft > 0.25f || chair.Direction == Vector2.Zero)
                {
                    var delta = Position - chair.Position;
                    chair.Direction = delta.Length() > 1f ? Vector2.Normalize(delta) : Vector2.UnitX;
                }

                if (chair.MoodLeft <= 0f)
                {
                    chair.Mood = ChairMood.Charging;
                }

                break;
            case ChairMood.Charging:
                var to = chair.Position + chair.Direction * (_level == 0 ? 620f : 700f) * dt;
                chair.Position = InsideRoom(to, Margin - 8f);
                if (chair.Position != to)
                {
                    chair.Mood = ChairMood.Dizzy;
                    chair.MoodLeft = DizzySeconds;
                    chair.Direction = Vector2.Zero;
                }

                break;
            case ChairMood.Dizzy when chair.MoodLeft <= 0f:
                chair.Mood = ChairMood.Aiming;
                chair.MoodLeft = AimSeconds;
                break;
        }
    }

    private void Collide()
    {
        foreach (var chair in _chairs.Where(chair => chair.Mood == ChairMood.Charging).ToArray())
        {
            var other = _chairs.FirstOrDefault(other => other != chair
                && other.Mood != ChairMood.Broken
                && Vector2.Distance(other.Position, chair.Position) < CrashDistance);
            if (other is not null && chair.Mood == ChairMood.Charging)
            {
                Announce(MinigameMoment.Crashed, (chair.Position + other.Position) / 2f);
                Break(chair);
                Break(other);
            }
            else if (SafeLeft <= 0f && chair.Mood == ChairMood.Charging && Vector2.Distance(chair.Position, Position) < HitDistance)
            {
                SafeLeft = SafeSeconds;
                AddMistake(MinigameMoment.Bumped, Position);
            }
        }
    }

    private void Break(WildChair chair)
    {
        chair.Mood = ChairMood.Broken;
        chair.MoodLeft = BrokenSeconds;
        Broken++;
        if (Broken >= Goal && Outcome == MinigameOutcome.Playing)
        {
            Outcome = MinigameOutcome.Won;
        }
    }
}

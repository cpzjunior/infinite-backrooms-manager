using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>A word flying across the meeting room.</summary>
public sealed class FlyingWord
{
    internal FlyingWord(Vector2 position, Vector2 velocity, int index)
    {
        Position = position;
        Velocity = velocity;
        Index = index;
    }

    /// <summary>Where it is.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Pixels per second.</summary>
    public Vector2 Velocity { get; }

    /// <summary>Which word it is; the scene decides how to write it.</summary>
    public int Index { get; }
}

/// <summary>
/// A meeting that never ends. The speaker throws words in patterns; dodge them, or stamp the ones that are
/// too close, but the stamp takes long to come back. Three words in the face lose.
/// </summary>
public sealed class MeetingGame : Minigame
{
    /// <summary>Different words in every language.</summary>
    public const int WordCount = 12;

    /// <summary>Half of the width of a word, as far as it hurts.</summary>
    public const float WordHalfWidth = 52f;

    /// <summary>Half of the height of a word, as far as it hurts.</summary>
    public const float WordHalfHeight = 17f;

    private const float BodyRadius = 13f;
    private const float SafeSeconds = 1.4f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<FlyingWord> _words = new();
    private float _nextAttack = 0.8f;
    private float _time;
    private int _attack;

    /// <summary>Starts the meeting.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the speech.</param>
    public MeetingGame(int level, IEventBus events, int seed)
        : base(MinigameId.Meeting, 28f, new Vector2(RoomMap.Width / 2f, 500f), events)
    {
        _level = level;
        _random = new Random(seed);
    }

    /// <summary>All words in the air.</summary>
    public IReadOnlyList<FlyingWord> Words => _words;

    /// <summary>Where the speaker is.</summary>
    public Vector2 Speaker => new(RoomMap.Width / 2f + MathF.Sin(_time * 0.9f) * 420f, 96f);

    /// <summary>Seconds in which nothing can hurt the manager, after a hit.</summary>
    public float SafeLeft { get; private set; }

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Won;

    /// <inheritdoc />
    protected override float HitPause => 2.6f;

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to)
    {
        // The stage belongs to the speaker.
        var inside = InsideRoom(to);
        return inside with { Y = MathF.Max(190f, inside.Y) };
    }

    /// <inheritdoc />
    protected override bool Stamp()
    {
        var hits = _words.RemoveAll(word => Vector2.Distance(word.Position, Position) <= StampRadius + 30f);
        Announce(hits > 0 ? MinigameMoment.StampHit : MinigameMoment.StampMissed, Position);
        return hits > 0;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        _time += dt;
        SafeLeft -= dt;
        _nextAttack -= dt;
        if (_nextAttack <= 0f)
        {
            Speak();
        }

        foreach (var word in _words)
        {
            word.Position += word.Velocity * dt;
        }

        _words.RemoveAll(word => word.Position.Y > RoomMap.Height + 40f || word.Position.X < -90f || word.Position.X > RoomMap.Width + 90f);
        var hit = SafeLeft > 0f ? null : _words.FirstOrDefault(Touches);
        if (hit is not null)
        {
            _words.Remove(hit);
            SafeLeft = SafeSeconds;
            AddMistake(MinigameMoment.Bumped, Position);
        }
    }

    private bool Touches(FlyingWord word)
    {
        var delta = Vector2.Abs(word.Position - Position);
        return delta.X < WordHalfWidth + BodyRadius && delta.Y < WordHalfHeight + BodyRadius;
    }

    /// <summary>One idea after the other, always in the same order: a pattern can be learned.</summary>
    private void Speak()
    {
        var progress = 1f - TimeLeft / TotalSeconds;
        var speed = (_level == 0 ? 195f : 230f) + progress * 45f;
        var toManager = Vector2.Normalize(Position - Speaker);
        switch (_attack % 3)
        {
            case 0:
                // A fan of words at the audience.
                var half = _level == 0 ? 1 : 2;
                for (var i = -half; i <= half; i++)
                {
                    var angle = MathF.Atan2(toManager.Y, toManager.X) + i * 0.34f;
                    Throw(Speaker, new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed);
                }

                _nextAttack = 1.3f - progress * 0.25f;
                break;
            case 1:
                // A slide that comes down with one hole in it.
                var hole = _random.Next(1, 8);
                for (var i = 0; i < 9; i++)
                {
                    if (i != hole && (i != hole + 1))
                    {
                        Throw(new Vector2(80f + i * 140f, 130f), new Vector2(0f, speed * 0.8f));
                    }
                }

                _nextAttack = 1.8f - progress * 0.3f;
                break;
            default:
                // Questions from the audience.
                for (var i = 0; i < 2 + _level; i++)
                {
                    var isLeft = _random.Next(2) == 0;
                    Throw(new Vector2(isLeft ? -60f : RoomMap.Width + 60f, _random.Next(220, 590)), new Vector2(isLeft ? speed : -speed, 0f));
                }

                _nextAttack = 1.25f - progress * 0.25f;
                break;
        }

        _attack++;
        Announce(MinigameMoment.RoundStarts, Speaker);
    }

    private void Throw(Vector2 start, Vector2 velocity) => _words.Add(new FlyingWord(start, velocity, _random.Next(WordCount)));
}

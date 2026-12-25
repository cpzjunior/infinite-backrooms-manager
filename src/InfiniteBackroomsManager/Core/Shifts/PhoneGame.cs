using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>A phone on the floor.</summary>
public sealed class RingingPhone
{
    internal RingingPhone(Vector2 position) => Position = position;

    /// <summary>Where it is.</summary>
    public Vector2 Position { get; }

    /// <summary>True while it rings.</summary>
    public bool IsRinging { get; internal set; }

    /// <summary>True if it has teeth: answering it is a mistake.</summary>
    public bool HasTeeth { get; internal set; }

    /// <summary>True while the teeth show. They come and go, so the player has to look twice.</summary>
    public bool ShowsTeeth { get; internal set; }

    internal float Clock { get; set; }
}

/// <summary>
/// Many phones ring and only one of them is a phone. Answering is stamping. Answer enough calls before the
/// clock runs out; answering one with teeth costs time.
/// </summary>
public sealed class PhoneGame : Minigame
{
    /// <summary>Seconds lost for answering the wrong phone.</summary>
    public const float Penalty = 5f;

    private const float CallSeconds = 6.5f;
    private const float LateSeconds = 2f;
    private const float PauseSeconds = 0.5f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<RingingPhone> _phones = new();
    private float _pause = PauseSeconds;
    private RingingPhone? _last;

    /// <summary>Plugs the phones in.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the calls.</param>
    public PhoneGame(int level, IEventBus events, int seed)
        : base(MinigameId.Phone, 32f, new Vector2(RoomMap.Width / 2f, RoomMap.Height / 2f + 10f), events)
    {
        _level = level;
        _random = new Random(seed);
        Goal = level == 0 ? 6 : 7;
        for (var i = 0; i < 8; i++)
        {
            // Around the room, so that the next call is always a run away.
            var angle = (i + 0.5f) / 8f * MathF.Tau;
            _phones.Add(new RingingPhone(new Vector2(640f + MathF.Cos(angle) * 480f, 325f + MathF.Sin(angle) * 215f)));
        }
    }

    /// <summary>Calls to answer.</summary>
    public int Goal { get; }

    /// <summary>Calls answered.</summary>
    public int Answered { get; private set; }

    /// <summary>All phones.</summary>
    public IReadOnlyList<RingingPhone> Phones => _phones;

    /// <summary>Seconds left to answer the call that is ringing.</summary>
    public float CallLeft { get; private set; }

    /// <summary>The phone the stamp would answer, if any.</summary>
    public RingingPhone? Target => _phones
        .Where(phone => phone.IsRinging && Vector2.Distance(phone.Position, Position) <= StampRadius)
        .MinBy(phone => Vector2.Distance(phone.Position, Position));

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Lost;

    /// <inheritdoc />
    protected override float Speed => 430f;

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to) => InsideRoom(to);

    /// <inheritdoc />
    protected override bool Stamp()
    {
        if (Target is not { } phone)
        {
            Announce(MinigameMoment.StampMissed, Position);
            return false;
        }

        if (phone.HasTeeth)
        {
            phone.IsRinging = false;
            TimeLeft = MathF.Max(0f, TimeLeft - Penalty);
            Announce(MinigameMoment.WrongObject, phone.Position);
            return true;
        }

        Answered++;
        _last = phone;
        Announce(MinigameMoment.Answered, phone.Position);
        HangUp();
        if (Answered >= Goal)
        {
            Outcome = MinigameOutcome.Won;
        }

        return true;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        if (_pause > 0f)
        {
            _pause -= dt;
            if (_pause <= 0f)
            {
                Ring();
            }

            return;
        }

        CallLeft -= dt;
        foreach (var phone in _phones)
        {
            phone.Clock += dt;
            phone.ShowsTeeth = phone.HasTeeth && phone.Clock % 1.3f < (_level == 0 ? 0.95f : 0.7f);
        }

        if (CallLeft <= 0f)
        {
            // They gave up. Nothing worse than starting another call.
            TimeLeft = MathF.Max(0f, TimeLeft - LateSeconds);
            HangUp();
        }
    }

    private void HangUp()
    {
        foreach (var phone in _phones)
        {
            phone.IsRinging = phone.HasTeeth = phone.ShowsTeeth = false;
        }

        _pause = PauseSeconds;
    }

    private void Ring()
    {
        CallLeft = CallSeconds;
        var candidates = _phones.Where(phone => phone != _last).ToArray();
        _random.Shuffle(candidates);

        // The first call is honest; then a biter joins every other call.
        var biters = Math.Min(4, (Answered + 1) / 2 + _level);
        for (var i = 0; i <= biters; i++)
        {
            candidates[i].IsRinging = true;
            candidates[i].HasTeeth = i > 0;
            candidates[i].Clock = (float)_random.NextDouble() * 1.3f;
        }

        Announce(MinigameMoment.RoundStarts, candidates[0].Position);
    }
}

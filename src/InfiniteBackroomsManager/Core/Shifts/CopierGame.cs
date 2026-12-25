using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>What the copiers are doing.</summary>
public enum CopierPhase
{
    /// <summary>The real one shows its eye.</summary>
    Showing,

    /// <summary>They change places.</summary>
    Shuffling,

    /// <summary>They come for the manager.</summary>
    Hunting,

    /// <summary>The real one was hit and the copies fall apart.</summary>
    Jammed,
}

/// <summary>A copier, real or copied.</summary>
public sealed class Copier
{
    internal Copier(bool isReal, int slot, Vector2 position)
    {
        IsReal = isReal;
        Slot = slot;
        Position = position;
    }

    /// <summary>True for the only one that matters.</summary>
    public bool IsReal { get; }

    /// <summary>Where it is.</summary>
    public Vector2 Position { get; internal set; }

    internal int Slot { get; set; }
}

/// <summary>
/// A boss: a copier that copies itself and shuffles the copies. Follow the real one with your eyes
/// and stamp it before they arrive. Two hits jam it for good.
/// </summary>
public sealed class CopierGame : Minigame
{
    /// <summary>Hits it takes.</summary>
    public const int Goal = 2;

    /// <summary>Seconds the real one shows itself.</summary>
    public const float ShowSeconds = 1.5f;

    /// <summary>Seconds of the paper jam after a hit.</summary>
    public const float JamSeconds = 1.3f;

    private const float TouchDistance = 58f;
    private const float WaitingY = 500f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<Copier> _copiers = new();
    private readonly List<Copier> _moving = new();
    private float _phaseLeft;
    private float _swapTime;
    private int _swapsLeft;
    private float _anger;

    /// <summary>Plugs the boss in.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the shuffles.</param>
    public CopierGame(int level, IEventBus events, int seed)
        : base(MinigameId.Copier, 45f, new Vector2(RoomMap.Width / 2f, 540f), events)
    {
        _level = level;
        _random = new Random(seed);
        StartRound();
    }

    /// <summary>What they are doing.</summary>
    public CopierPhase Phase { get; private set; }

    /// <summary>All of them, in no useful order.</summary>
    public IReadOnlyList<Copier> Copiers => _copiers;

    /// <summary>Hits so far.</summary>
    public int Hits { get; private set; }

    /// <summary>Seconds left of the current phase, when it has a length.</summary>
    public float PhaseLeft => MathF.Max(0f, _phaseLeft);

    /// <summary>The copier the stamp would hit, if any.</summary>
    public Copier? Target => Phase != CopierPhase.Hunting
        ? null
        : _copiers
            .Where(copier => Vector2.Distance(copier.Position, Position) <= StampRadius + 20f)
            .MinBy(copier => Vector2.Distance(copier.Position, Position));

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Lost;

    private float SwapSeconds => (_level == 0 ? 0.62f : 0.48f) - Hits * 0.12f;

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to)
    {
        // While they shuffle, the manager stays below: nobody may camp next to the real one.
        var inside = InsideRoom(to);
        return Phase is CopierPhase.Showing or CopierPhase.Shuffling ? inside with { Y = MathF.Max(inside.Y, MathF.Min(start.Y, WaitingY)) } : inside;
    }

    /// <inheritdoc />
    protected override bool Stamp()
    {
        if (Target is not { } copier)
        {
            Announce(MinigameMoment.StampMissed, Position);
            return false;
        }

        if (copier.IsReal)
        {
            Hits++;
            Phase = CopierPhase.Jammed;
            _phaseLeft = JamSeconds;
            Announce(MinigameMoment.Crashed, copier.Position);
        }
        else
        {
            // One less to choose from, but the others get angry.
            _copiers.Remove(copier);
            _anger += 0.35f;
            Announce(MinigameMoment.WrongObject, copier.Position);
        }

        return true;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        _phaseLeft -= dt;
        if ((Phase is CopierPhase.Showing or CopierPhase.Shuffling) && Position.Y < WaitingY)
        {
            // Blown back by the fans of the copiers.
            Position = Position with { Y = MathF.Min(WaitingY, Position.Y + 700f * dt) };
        }

        switch (Phase)
        {
            case CopierPhase.Showing when _phaseLeft <= 0f:
                Phase = CopierPhase.Shuffling;
                _swapsLeft = 4 + Hits * 3 + _level;
                StartSwap();
                break;
            case CopierPhase.Shuffling:
                Swap(dt);
                break;
            case CopierPhase.Hunting:
                Hunt(dt);
                break;
            case CopierPhase.Jammed:
                TimeLeft += dt;
                if (_phaseLeft <= 0f)
                {
                    if (Hits >= Goal)
                    {
                        Outcome = MinigameOutcome.Won;
                    }
                    else
                    {
                        StartRound();
                    }
                }

                break;
        }
    }

    private Vector2 SlotPosition(int slot)
    {
        var count = 3 + Hits + _level;
        return new Vector2(RoomMap.Width / 2f + (slot - (count - 1) / 2f) * 190f, 190f);
    }

    private void StartRound()
    {
        _copiers.Clear();
        _anger = 0f;
        var count = 3 + Hits + _level;
        var real = _random.Next(count);
        for (var slot = 0; slot < count; slot++)
        {
            _copiers.Add(new Copier(slot == real, slot, SlotPosition(slot)));
        }

        Phase = CopierPhase.Showing;
        _phaseLeft = ShowSeconds;
        Announce(MinigameMoment.RoundStarts, SlotPosition(real));
    }

    private void StartSwap()
    {
        _swapTime = 0f;
        _moving.Clear();
        var first = _copiers[_random.Next(_copiers.Count)];

        // The real one takes part in most of the swaps; otherwise it would be enough to stare at it.
        if (_random.Next(3) > 0)
        {
            first = _copiers.First(copier => copier.IsReal);
        }

        var others = _copiers.Where(copier => copier != first).ToArray();
        _moving.Add(first);
        _moving.Add(others[_random.Next(others.Length)]);
    }

    private void Swap(float dt)
    {
        _swapTime += dt / SwapSeconds;
        var t = Math.Clamp(_swapTime, 0f, 1f);
        var smooth = t * t * (3f - 2f * t);
        for (var i = 0; i < 2; i++)
        {
            // One passes in front and the other behind, so the eye can follow.
            var start = SlotPosition(_moving[i].Slot);
            var end = SlotPosition(_moving[1 - i].Slot);
            var arc = MathF.Sin(t * MathF.PI) * (i == 0 ? 75f : -75f);
            _moving[i].Position = Vector2.Lerp(start, end, smooth) + new Vector2(0f, arc);
        }

        if (_swapTime < 1f)
        {
            return;
        }

        (_moving[0].Slot, _moving[1].Slot) = (_moving[1].Slot, _moving[0].Slot);
        _swapsLeft--;
        if (_swapsLeft > 0)
        {
            StartSwap();
        }
        else
        {
            Phase = CopierPhase.Hunting;
            Announce(MinigameMoment.DarkAwakes, Position);
        }
    }

    private void Hunt(float dt)
    {
        var speed = (75f + Hits * 12f + _level * 20f) * (1f + _anger);
        foreach (var copier in _copiers)
        {
            var delta = Position - copier.Position;
            if (delta.Length() < TouchDistance)
            {
                AddMistake(MinigameMoment.Bumped, Position);
                if (Outcome == MinigameOutcome.Playing)
                {
                    StartRound();
                }

                return;
            }

            copier.Position += Vector2.Normalize(delta) * speed * dt;
        }

        // They push each other aside instead of becoming one pile.
        foreach (var copier in _copiers)
        {
            foreach (var other in _copiers)
            {
                var gap = copier.Position - other.Position;
                if (copier != other && gap.Length() is > 0.1f and < 96f)
                {
                    copier.Position += Vector2.Normalize(gap) * (96f - gap.Length()) * 0.5f;
                }
            }
        }
    }
}

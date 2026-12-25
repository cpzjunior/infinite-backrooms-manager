using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>The minigames.</summary>
public enum MinigameId
{
    /// <summary>Creatures come for the mug.</summary>
    Invasion,

    /// <summary>Fetch something and outrun the dark.</summary>
    Hallway,

    /// <summary>One of the objects is alive and pretends not to be.</summary>
    Impostor,

    /// <summary>The lights are out and only what is lit stands still.</summary>
    Blackout,

    /// <summary>Several phones ring; some of them bite.</summary>
    Phone,

    /// <summary>Office chairs on the loose.</summary>
    Chairs,

    /// <summary>Not everybody who leaves the elevator is somebody.</summary>
    Elevator,

    /// <summary>Flames that spread.</summary>
    Fire,

    /// <summary>A way out between walls that change their minds.</summary>
    Maze,

    /// <summary>A speaker, his slides and nowhere to hide.</summary>
    Meeting,

    /// <summary>Boss: a copier that copies itself.</summary>
    Copier,

    /// <summary>Boss: a demon who burns whatever he sees moving.</summary>
    Demon,
}

/// <summary>How a minigame is going.</summary>
public enum MinigameOutcome
{
    /// <summary>Still being played.</summary>
    Playing,

    /// <summary>Won.</summary>
    Won,

    /// <summary>Lost.</summary>
    Lost,
}

/// <summary>Things that deserve a sound or a shake.</summary>
public enum MinigameMoment
{
    /// <summary>The stamp hit nothing.</summary>
    StampMissed,

    /// <summary>The stamp hit a creature.</summary>
    StampHit,

    /// <summary>A creature took the mug.</summary>
    MugTaken,

    /// <summary>The mug is free again.</summary>
    MugFreed,

    /// <summary>The manager picked something up.</summary>
    PickedUp,

    /// <summary>The dark starts to move.</summary>
    DarkAwakes,

    /// <summary>A creature bumped into the manager.</summary>
    Bumped,

    /// <summary>An impostor was unmasked.</summary>
    Unmasked,

    /// <summary>An innocent object was stamped.</summary>
    WrongObject,

    /// <summary>A new round starts: phones ring, doors open, copies come out.</summary>
    RoundStarts,

    /// <summary>The right phone was answered.</summary>
    Answered,

    /// <summary>Something big broke.</summary>
    Crashed,

    /// <summary>The boss turned around.</summary>
    BossTurns,

    /// <summary>The boss saw the manager move.</summary>
    Spotted,

    /// <summary>Something that is not a person got away.</summary>
    Escaped,

    /// <summary>The walls are about to change.</summary>
    WallsWarn,

    /// <summary>The walls changed.</summary>
    WallsMoved,
}

/// <summary>Something happened in a minigame.</summary>
/// <param name="Moment">What.</param>
/// <param name="Position">Where, in the coordinates of the minigame.</param>
public readonly record struct MinigameHappened(MinigameMoment Moment, Vector2 Position);

/// <summary>What the player wants. All minigames use the same two things: walk and stamp.</summary>
/// <param name="Direction">Where to walk; longer than 1 is cut to 1.</param>
/// <param name="Stamp">True when the button goes down.</param>
public readonly record struct MinigameCommand(Vector2 Direction, bool Stamp = false);

/// <summary>
/// The common part of every minigame: the manager, his stamp and a clock. A subclass adds the
/// trouble and decides when the player won or lost.
/// </summary>
public abstract class Minigame
{
    /// <summary>Reach of the stamp, in pixels.</summary>
    public const float StampRadius = 88f;

    /// <summary>Longest step accepted; a slow frame slows the game down instead of skipping things.</summary>
    protected const float MaxStepSeconds = 1f / 30f;

    /// <summary>Mistakes that lose a minigame, in those that count them.</summary>
    public const int MaxMistakes = 3;

    private const float MissPause = 0.75f;

    private readonly IEventBus _events;
    private float _stampPause;
    private float _fullPause = MissPause;

    /// <summary>Starts a minigame.</summary>
    /// <param name="id">Which one.</param>
    /// <param name="seconds">Length.</param>
    /// <param name="start">Where the manager starts.</param>
    /// <param name="events">Where moments are announced.</param>
    protected Minigame(MinigameId id, float seconds, Vector2 start, IEventBus events)
    {
        Id = id;
        TotalSeconds = seconds;
        TimeLeft = seconds;
        Position = start;
        _events = events;
    }

    /// <summary>Which one it is.</summary>
    public MinigameId Id { get; }

    /// <summary>Length.</summary>
    public float TotalSeconds { get; }

    /// <summary>Seconds left.</summary>
    public float TimeLeft { get; protected set; }

    /// <summary>How it is going.</summary>
    public MinigameOutcome Outcome { get; protected set; }

    /// <summary>Mistakes so far; always 0 in the minigames that do not count them.</summary>
    public int Mistakes { get; private set; }

    /// <summary>Position of the manager.</summary>
    public Vector2 Position { get; protected set; }

    /// <summary>Where the manager looks.</summary>
    public Vector2 Facing { get; private set; } = new(0f, 1f);

    /// <summary>True if the manager is moving.</summary>
    public bool IsWalking { get; private set; }

    /// <summary>1 when the stamp is ready; less while the arm comes back up.</summary>
    public float StampReadiness => Math.Clamp(1f - _stampPause / _fullPause, 0f, 1f);

    /// <summary>Seconds between a stamp that hit something and the next one.</summary>
    protected virtual float HitPause => 0.3f;

    /// <summary>Speed of the manager, in pixels per second.</summary>
    protected virtual float Speed => 340f;

    /// <summary>Advances the minigame.</summary>
    /// <param name="deltaSeconds">Seconds since the last step.</param>
    /// <param name="command">What the player wants.</param>
    public void Update(float deltaSeconds, MinigameCommand command)
    {
        if (Outcome != MinigameOutcome.Playing)
        {
            return;
        }

        var dt = Math.Clamp(deltaSeconds, 0f, MaxStepSeconds);
        TimeLeft = MathF.Max(0f, TimeLeft - dt);
        _stampPause -= dt;
        Walk(dt, command.Direction);
        if (command.Stamp && _stampPause <= 0f)
        {
            // A miss takes longer to recover from, so hammering the button is a bad plan.
            _fullPause = Stamp() ? HitPause : MissPause;
            _stampPause = _fullPause;
        }

        Advance(dt);
        if (Outcome == MinigameOutcome.Playing && TimeLeft <= 0f)
        {
            Outcome = OutcomeAtTheEnd;
        }
    }

    /// <summary>What happens when the clock runs out.</summary>
    protected abstract MinigameOutcome OutcomeAtTheEnd { get; }

    /// <summary>Moves everything but the manager.</summary>
    /// <param name="dt">Seconds since the last step.</param>
    protected abstract void Advance(float dt);

    /// <summary>The stamp comes down.</summary>
    /// <returns>True if it hit something.</returns>
    protected abstract bool Stamp();

    /// <summary>Keeps the manager where he may be.</summary>
    /// <param name="start">Where he was.</param>
    /// <param name="to">Where he wants to go.</param>
    /// <returns>Where he ends up.</returns>
    protected abstract Vector2 Constrain(Vector2 start, Vector2 to);

    /// <summary>Announces a moment.</summary>
    /// <param name="moment">What happened.</param>
    /// <param name="position">Where.</param>
    protected void Announce(MinigameMoment moment, Vector2 position) => _events.Publish(new MinigameHappened(moment, position));

    /// <summary>Counts a mistake; the last one loses the minigame.</summary>
    /// <param name="moment">What went wrong.</param>
    /// <param name="position">Where.</param>
    protected void AddMistake(MinigameMoment moment, Vector2 position)
    {
        Mistakes++;
        Announce(moment, position);
        if (Mistakes >= MaxMistakes)
        {
            Outcome = MinigameOutcome.Lost;
        }
    }

    /// <summary>Keeps a point inside a room with walls all around.</summary>
    /// <param name="point">The point.</param>
    /// <param name="margin">Distance to the walls.</param>
    /// <returns>The closest point inside.</returns>
    protected static Vector2 InsideRoom(Vector2 point, float margin = 56f) =>
        Vector2.Clamp(point, new Vector2(margin), new Vector2(RoomMap.Width - margin, RoomMap.Height - margin));

    private void Walk(float dt, Vector2 direction)
    {
        var length = direction.Length();
        IsWalking = length > 0.01f && Speed > 0f;
        if (!IsWalking)
        {
            return;
        }

        // Without this, diagonals would be 41% faster.
        direction = length > 1f ? direction / length : direction;
        Facing = direction / direction.Length();
        Position = Constrain(Position, Position + direction * Speed * dt);
    }
}

/// <summary>What a minigame shift is showing.</summary>
public enum MinigamePhase
{
    /// <summary>One sentence and a countdown.</summary>
    Ready,

    /// <summary>Playing.</summary>
    Playing,

    /// <summary>Won or lost, and why.</summary>
    Verdict,

    /// <summary>The audit.</summary>
    Finished,
}

/// <summary>What the game knows about its minigames as a group.</summary>
public static class Minigames
{
    /// <summary>The ones that end a shift.</summary>
    public static readonly IReadOnlyList<MinigameId> Bosses = new[] { MinigameId.Copier, MinigameId.Demon };

    /// <summary>All the others.</summary>
    public static readonly IReadOnlyList<MinigameId> Common = Enum.GetValues<MinigameId>().Except(Bosses).ToArray();

    /// <summary>Tells if a minigame is a boss.</summary>
    /// <param name="id">Which one.</param>
    public static bool IsBoss(MinigameId id) => Bosses.Contains(id);

    /// <summary>The boss that comes after another one.</summary>
    /// <param name="boss">Which one.</param>
    public static MinigameId OtherBoss(MinigameId boss) => boss == MinigameId.Copier ? MinigameId.Demon : MinigameId.Copier;

    /// <summary>Starts a minigame.</summary>
    /// <param name="id">Which one.</param>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">The same seed gives the same minigame.</param>
    public static Minigame Create(MinigameId id, int level, IEventBus events, int seed) => id switch
    {
        MinigameId.Invasion => new InvasionGame(level, events, seed),
        MinigameId.Hallway => new HallwayGame(level, events, seed),
        MinigameId.Impostor => new ImpostorGame(level, events, seed),
        MinigameId.Blackout => new BlackoutGame(level, events, seed),
        MinigameId.Phone => new PhoneGame(level, events, seed),
        MinigameId.Chairs => new ChairsGame(level, events, seed),
        MinigameId.Elevator => new ElevatorGame(level, events, seed),
        MinigameId.Fire => new FireGame(level, events, seed),
        MinigameId.Maze => new MazeGame(level, events, seed),
        MinigameId.Meeting => new MeetingGame(level, events, seed),
        MinigameId.Copier => new CopierGame(level, events, seed),
        MinigameId.Demon => new DemonGame(level, events, seed),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown minigame."),
    };
}

/// <summary>
/// Deals the minigames of the quick shifts like a deck of cards: none comes back before all the others
/// have been played. The bosses take turns.
/// </summary>
public sealed class MinigameDeck
{
    private readonly Random _random;
    private readonly List<MinigameId> _cards = new();
    private MinigameId _boss;

    /// <summary>Creates the deck.</summary>
    /// <param name="seed">The same seed gives the same order.</param>
    public MinigameDeck(int seed)
    {
        _random = new Random(seed);
        _boss = Minigames.Bosses[_random.Next(Minigames.Bosses.Count)];
    }

    /// <summary>Takes minigames from the deck.</summary>
    /// <param name="count">How many.</param>
    /// <returns>Different minigames, without bosses.</returns>
    public IReadOnlyList<MinigameId> Deal(int count)
    {
        var hand = new List<MinigameId>();
        while (hand.Count < count)
        {
            if (_cards.Count == 0)
            {
                var fresh = Minigames.Common.Except(hand).ToArray();
                _random.Shuffle(fresh);
                _cards.AddRange(fresh);
            }

            hand.Add(_cards[^1]);
            _cards.RemoveAt(_cards.Count - 1);
        }

        return hand;
    }

    /// <summary>Takes the next boss: never the same one twice in a row.</summary>
    /// <returns>A boss.</returns>
    public MinigameId NextBoss() => _boss = Minigames.OtherBoss(_boss);
}

/// <summary>
/// A short shift: a few minigames and then the bosses. A lost minigame is a warning and the shift goes
/// on. A boss has to be beaten: losing to it is a warning too, and the other boss takes its place. The
/// third warning ends the shift.
/// </summary>
public sealed class MinigameShift
{
    /// <summary>Warnings that get the manager fired.</summary>
    public const int MaxWarnings = 3;

    /// <summary>Length of the introduction of a minigame.</summary>
    public const float ReadySeconds = 3.6f;

    /// <summary>Length of the verdict.</summary>
    public const float VerdictSeconds = 2.2f;

    private readonly IEventBus _events;
    private readonly Random _random;
    private readonly List<Round> _rounds;
    private int _index;

    /// <summary>Starts a shift.</summary>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">The same seed and plan give the same shift.</param>
    /// <param name="plan">The minigames, in order.</param>
    public MinigameShift(IEventBus events, int seed, ShiftPlan plan)
    {
        _events = events;
        _random = new Random(seed);
        _rounds = plan.Rounds.ToList();
        Current = Create();
        PhaseLeft = ReadySeconds;
    }

    /// <summary>What is on screen.</summary>
    public MinigamePhase Phase { get; private set; }

    /// <summary>Seconds left of the introduction or of the verdict.</summary>
    public float PhaseLeft { get; private set; }

    /// <summary>The minigame on screen.</summary>
    public Minigame Current { get; private set; }

    /// <summary>Minigames won.</summary>
    public int Wins { get; private set; }

    /// <summary>Warnings so far.</summary>
    public int Warnings { get; private set; }

    /// <summary>Minigames in the shift.</summary>
    public int Total => _rounds.Count;

    /// <summary>Bosses at the end of the shift.</summary>
    public int BossCount => _rounds.Count(round => Minigames.IsBoss(round.Id));

    /// <summary>Number of the current minigame, from 1.</summary>
    public int Number => _index + 1;

    /// <summary>True if the third warning ended the shift.</summary>
    public bool IsFired => Warnings >= MaxWarnings;

    /// <summary>True if a finished shift deserves approval: not fired, and at least one minigame won.</summary>
    public bool IsPassed => !IsFired && Wins > 0;

    /// <summary>Stars of a finished shift: 3 without warnings, 2 with one, 1 with two and 0 when fired.</summary>
    public int Stars => ShiftCatalog.StarsPerShift - Math.Min(Warnings, MaxWarnings);

    /// <summary>Advances the shift.</summary>
    /// <param name="deltaSeconds">Seconds since the last step.</param>
    /// <param name="command">What the player wants.</param>
    public void Update(float deltaSeconds, MinigameCommand command)
    {
        switch (Phase)
        {
            case MinigamePhase.Ready:
                PhaseLeft -= deltaSeconds;
                if (PhaseLeft <= 0f)
                {
                    Phase = MinigamePhase.Playing;
                }

                break;
            case MinigamePhase.Playing:
                Current.Update(deltaSeconds, command);
                if (Current.Outcome != MinigameOutcome.Playing)
                {
                    Judge(Current.Outcome);
                }

                break;
            case MinigamePhase.Verdict:
                PhaseLeft -= deltaSeconds;
                if (PhaseLeft <= 0f)
                {
                    Next();
                }

                break;
        }
    }

    /// <summary>Debug only: ends the current minigame at once.</summary>
    /// <param name="isWon">True to win it.</param>
    public void Skip(bool isWon)
    {
        if (Phase is MinigamePhase.Ready or MinigamePhase.Playing)
        {
            Judge(isWon ? MinigameOutcome.Won : MinigameOutcome.Lost);
        }
    }

    /// <summary>True if the last minigame was won.</summary>
    public bool LastWon { get; private set; }

    private void Judge(MinigameOutcome outcome)
    {
        LastWon = outcome == MinigameOutcome.Won;
        Wins += LastWon ? 1 : 0;
        Warnings += LastWon ? 0 : 1;
        Phase = MinigamePhase.Verdict;
        PhaseLeft = VerdictSeconds;
    }

    private void Next()
    {
        var round = _rounds[_index];
        if (!LastWon && Minigames.IsBoss(round.Id))
        {
            // Nobody leaves without beating a boss, but the same one twice in a row is boring.
            _rounds[_index] = round with { Id = Minigames.OtherBoss(round.Id) };
            if (_index + 1 < _rounds.Count && _rounds[_index + 1].Id == _rounds[_index].Id)
            {
                _rounds[_index + 1] = round;
            }
        }
        else
        {
            _index++;
        }

        if (IsFired || _index == _rounds.Count)
        {
            _index = Math.Min(_index, _rounds.Count - 1);
            Phase = MinigamePhase.Finished;
            return;
        }

        Current = Create();
        Phase = MinigamePhase.Ready;
        PhaseLeft = ReadySeconds;
    }

    private Minigame Create() => Minigames.Create(_rounds[_index].Id, _rounds[_index].Level, _events, _random.Next());
}

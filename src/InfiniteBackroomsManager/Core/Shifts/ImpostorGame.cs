using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>How an impostor gives itself away.</summary>
public enum Tell
{
    /// <summary>It behaves.</summary>
    None,

    /// <summary>It opens its eye.</summary>
    Peek,

    /// <summary>It hops.</summary>
    Hop,

    /// <summary>It sneaks a little to one side.</summary>
    Sneak,
}

/// <summary>An object in the room, honest or not.</summary>
public sealed class Suspect
{
    internal Suspect(StockItem item, Vector2 position)
    {
        Item = item;
        Position = position;
    }

    /// <summary>What it looks like.</summary>
    public StockItem Item { get; }

    /// <summary>Where it stands.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>True after an unfair stamp: it cannot be stamped again.</summary>
    public bool IsCleared { get; internal set; }
}

/// <summary>
/// A room full of ordinary objects, except that one of them is alive. It only moves when the manager is
/// not close, so watching from a distance is as important as running.
/// </summary>
public sealed class ImpostorGame : Minigame
{
    /// <summary>Impostors to unmask.</summary>
    public const int Goal = 3;

    /// <summary>Seconds lost for stamping an honest object.</summary>
    public const float Penalty = 5f;

    /// <summary>Within this distance the impostor does not dare to move.</summary>
    public const float ShyDistance = 150f;

    private const float Margin = 56f;
    private const float RevealSeconds = 1.1f;

    private readonly Random _random;
    private readonly int _level;
    private readonly List<Suspect> _suspects = new();
    private float _nextTell;
    private float _tellLeft;
    private float _sneak;

    /// <summary>Fills the room.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of the disguises.</param>
    public ImpostorGame(int level, IEventBus events, int seed)
        : base(MinigameId.Impostor, 40f, new Vector2(RoomMap.Width / 2f, RoomMap.Height / 2f), events)
    {
        _level = level;
        _random = new Random(seed);
        Arrange();
    }

    /// <summary>Everything in the room.</summary>
    public IReadOnlyList<Suspect> Suspects => _suspects;

    /// <summary>The one that is alive.</summary>
    public Suspect Impostor { get; private set; } = null!;

    /// <summary>What the impostor is doing right now.</summary>
    public Tell CurrentTell { get; private set; }

    /// <summary>Impostors unmasked.</summary>
    public int Found { get; private set; }

    /// <summary>Seconds left of the escape of an unmasked impostor; 0 while searching.</summary>
    public float RevealLeft { get; private set; }

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Lost;

    /// <summary>The object the stamp would hit, if any.</summary>
    public Suspect? Target => RevealLeft > 0f
        ? null
        : _suspects
            .Where(suspect => !suspect.IsCleared && Vector2.Distance(suspect.Position, Position) <= StampRadius)
            .MinBy(suspect => Vector2.Distance(suspect.Position, Position));

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to) =>
        Vector2.Clamp(to, new Vector2(Margin), new Vector2(RoomMap.Width - Margin, RoomMap.Height - Margin));

    /// <inheritdoc />
    protected override bool Stamp()
    {
        if (Target is not { } target)
        {
            Announce(MinigameMoment.StampMissed, Position);
            return false;
        }

        if (target == Impostor)
        {
            Found++;
            RevealLeft = RevealSeconds;
            CurrentTell = Tell.Peek;
            Announce(MinigameMoment.Unmasked, target.Position);
        }
        else
        {
            target.IsCleared = true;
            TimeLeft = MathF.Max(0f, TimeLeft - Penalty);
            Announce(MinigameMoment.WrongObject, target.Position);
        }

        return true;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        if (RevealLeft > 0f)
        {
            // Time stands still during the escape: the player earned a second to enjoy it.
            TimeLeft += dt;
            RevealLeft -= dt;
            if (RevealLeft <= 0f)
            {
                if (Found >= Goal)
                {
                    Outcome = MinigameOutcome.Won;
                }
                else
                {
                    Arrange();
                }
            }

            return;
        }

        if (Vector2.Distance(Impostor.Position, Position) < ShyDistance)
        {
            CurrentTell = Tell.None;
            _nextTell = MathF.Max(_nextTell, 0.35f);
            return;
        }

        if (CurrentTell != Tell.None)
        {
            _tellLeft -= dt;
            if (CurrentTell == Tell.Sneak)
            {
                Impostor.Position += new Vector2(_sneak * dt, 0f);
            }

            if (_tellLeft <= 0f)
            {
                CurrentTell = Tell.None;
                _nextTell = 0.7f + (float)_random.NextDouble() * 1.1f;
            }

            return;
        }

        _nextTell -= dt;
        if (_nextTell <= 0f)
        {
            // The first one only peeks, which is the easiest to notice. The others vary.
            CurrentTell = Found == 0 && _level == 0 ? Tell.Peek : (Tell)_random.Next((int)Tell.Peek, (int)Tell.Sneak + 1);
            _tellLeft = (_level == 0 ? 0.85f : 0.6f) - Found * 0.08f;
            _sneak = (_random.Next(2) == 0 ? 1f : -1f) * 34f;
        }
    }

    /// <summary>Puts a new set of objects on a loose grid and hides an impostor among them.</summary>
    private void Arrange()
    {
        _suspects.Clear();
        var columns = _level == 0 ? 4 + Found : 6;
        const int rows = 3;
        var spacing = new Vector2((RoomMap.Width - 240f) / (columns - 1), 190f);
        var kinds = Enum.GetValues<ObjectKind>();
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var jitter = new Vector2(_random.Next(-24, 25), _random.Next(-20, 21));
                var item = new StockItem(_suspects.Count + 1, kinds[_random.Next(kinds.Length)]) { IsAsleep = true };
                _suspects.Add(new Suspect(item, new Vector2(120f, 130f) + new Vector2(column, row) * spacing + jitter));
            }
        }

        // Never right next to the manager: it would be too shy to give itself away.
        var hidden = _suspects.Where(suspect => Vector2.Distance(suspect.Position, Position) > ShyDistance + 60f).ToArray();
        Impostor = hidden[_random.Next(hidden.Length)];
        CurrentTell = Tell.None;
        _nextTell = 0.8f;
    }
}

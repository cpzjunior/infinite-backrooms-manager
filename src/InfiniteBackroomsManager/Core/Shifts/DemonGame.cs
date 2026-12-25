using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>Where the demon looks.</summary>
public enum DemonGaze
{
    /// <summary>At the wall. Run.</summary>
    Away,

    /// <summary>He is about to turn. Stop.</summary>
    Turning,

    /// <summary>At the manager. Do not breathe.</summary>
    Watching,
}

/// <summary>
/// A boss: a demon whose eyes burn whatever moves. Walk while he looks at the wall, take his mug and
/// bring it home. Once he misses it he gets furious and turns around more often. Burning three
/// times loses.
/// </summary>
public sealed class DemonGame : Minigame
{
    /// <summary>Line to cross with the mug.</summary>
    public const float HomeX = 130f;

    /// <summary>Where the demon stands.</summary>
    public static readonly Vector2 Demon = new(1170f, 320f);

    /// <summary>Where his mug is.</summary>
    public static readonly Vector2 Mug = new(1040f, 320f);

    private const float PickUpDistance = 52f;
    private const float Grace = 0.18f;

    private readonly Random _random;
    private readonly int _level;
    private float _gazeLeft = 2.2f;
    private float _watched;
    private bool _isForgiven;

    /// <summary>Summons the demon.</summary>
    /// <param name="level">Difficulty: 0 or 1.</param>
    /// <param name="events">Where moments are announced.</param>
    /// <param name="seed">Seed of his nerves.</param>
    public DemonGame(int level, IEventBus events, int seed)
        : base(MinigameId.Demon, 40f, new Vector2(80f, RoomMap.Height / 2f), events)
    {
        _level = level;
        _random = new Random(seed);
    }

    /// <summary>Where the demon looks.</summary>
    public DemonGaze Gaze { get; private set; }

    /// <summary>True once the manager has the mug.</summary>
    public bool HasMug { get; private set; }

    /// <inheritdoc />
    protected override MinigameOutcome OutcomeAtTheEnd => MinigameOutcome.Lost;

    /// <inheritdoc />
    protected override float Speed => 165f;

    /// <inheritdoc />
    protected override Vector2 Constrain(Vector2 start, Vector2 to)
    {
        var inside = InsideRoom(to);
        return inside with { X = MathF.Min(inside.X, Demon.X - 70f) };
    }

    /// <inheritdoc />
    protected override bool Stamp()
    {
        // A stamp is noisy. There is nothing to hit here, and it counts as moving.
        Announce(MinigameMoment.StampMissed, Position);
        if (Gaze == DemonGaze.Watching)
        {
            See();
        }

        return false;
    }

    /// <inheritdoc />
    protected override void Advance(float dt)
    {
        _gazeLeft -= dt;
        if (_gazeLeft <= 0f)
        {
            Look();
        }

        if (Gaze == DemonGaze.Watching)
        {
            _watched += dt;
            if (IsWalking && _watched > Grace)
            {
                See();
            }
        }

        if (Outcome != MinigameOutcome.Playing)
        {
            return;
        }

        if (!HasMug && Vector2.Distance(Position, Mug) < PickUpDistance)
        {
            HasMug = true;
            Announce(MinigameMoment.PickedUp, Mug);

            // He notices, and turns around at once.
            if (Gaze == DemonGaze.Away)
            {
                _gazeLeft = MathF.Min(_gazeLeft, 0.35f);
            }
        }
        else if (HasMug && Position.X <= HomeX)
        {
            Outcome = MinigameOutcome.Won;
        }
    }

    /// <summary>One mistake per look: the player gets time to let go of the key.</summary>
    private void See()
    {
        if (!_isForgiven)
        {
            _isForgiven = true;
            AddMistake(MinigameMoment.Spotted, Position);
        }
    }

    private void Look()
    {
        var luck = (float)_random.NextDouble();
        switch (Gaze)
        {
            case DemonGaze.Away:
                Gaze = DemonGaze.Turning;
                _gazeLeft = (_level == 0 ? 0.65f : 0.5f) - (HasMug ? 0.08f : 0f);
                Announce(MinigameMoment.RoundStarts, Demon);
                break;
            case DemonGaze.Turning when _level > 0 && luck < 0.25f:
                // He changed his mind. The nerves of the player did not.
                Gaze = DemonGaze.Away;
                _gazeLeft = 0.8f + luck;
                break;
            case DemonGaze.Turning:
                Gaze = DemonGaze.Watching;
                _gazeLeft = 0.9f + luck * 0.8f;
                _watched = 0f;
                _isForgiven = false;
                Announce(MinigameMoment.BossTurns, Demon);
                break;
            case DemonGaze.Watching:
                Gaze = DemonGaze.Away;
                _gazeLeft = ((_level == 0 ? 1.7f : 1.2f) + luck * 1.6f) * (HasMug ? 0.7f : 1f);
                break;
        }
    }
}

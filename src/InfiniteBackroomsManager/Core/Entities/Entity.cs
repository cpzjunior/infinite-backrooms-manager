using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Core.Entities;

/// <summary>The creatures that do not respect the rules of the workplace.</summary>
public enum EntityKind
{
    /// <summary>Takes objects and leaves them a few rooms away. It always means to return them.</summary>
    Borrower,

    /// <summary>Moves objects to another shelf, where they look better.</summary>
    Rearranger,

    /// <summary>Eats the corners of things.</summary>
    Gnawer,
}

/// <summary>What sets one entity apart from another, as data.</summary>
/// <param name="Kind">Which one.</param>
/// <param name="Speed">Walking speed, in room pixels per second.</param>
/// <param name="CarryingSpeed">Speed while carrying an object.</param>
/// <param name="WorkSeconds">Time in front of a shelf before the damage is done: the time to react.</param>
/// <param name="Deeds">How many objects it touches before leaving.</param>
public sealed record EntityProfile(EntityKind Kind, float Speed, float CarryingSpeed, float WorkSeconds, int Deeds);

/// <summary>The profiles of all entities.</summary>
public static class EntityCatalog
{
    /// <summary>Every profile.</summary>
    public static readonly IReadOnlyList<EntityProfile> All = new[]
    {
        // Slower than the manager (250) even at its best: whoever notices in time can catch it.
        new EntityProfile(EntityKind.Borrower, 150f, 165f, 3f, 1),
        new EntityProfile(EntityKind.Rearranger, 135f, 135f, 2.5f, 2),
        new EntityProfile(EntityKind.Gnawer, 110f, 110f, 5f, 3),
    };

    /// <summary>The profile of an entity.</summary>
    /// <param name="kind">Which one.</param>
    public static EntityProfile Get(EntityKind kind) => All.First(profile => profile.Kind == kind);
}

/// <summary>What an entity is doing.</summary>
public enum EntityState
{
    /// <summary>Walking to a shelf.</summary>
    Approaching,

    /// <summary>Busy in front of a shelf.</summary>
    Working,

    /// <summary>Carrying an object to another shelf (Rearranger).</summary>
    Moving,

    /// <summary>Walking out through a door.</summary>
    Leaving,

    /// <summary>Far away, looking for a corner to leave the object in (Borrower).</summary>
    Hiding,

    /// <summary>Reading the word "DENIED" on its own forehead.</summary>
    Stunned,

    /// <summary>No longer in the building, or never was.</summary>
    Gone,
}

/// <summary>One visitor. <see cref="EntityCrew"/> moves it; everybody else only looks.</summary>
public sealed class Entity
{
    /// <summary>Creates a visitor in the doorway of the storeroom.</summary>
    /// <param name="profile">Its habits.</param>
    /// <param name="door">The door it comes in by.</param>
    public Entity(EntityProfile profile, Side door)
    {
        Profile = profile;
        Cell = RoomMap.DoorCell(door);
        NextCell = Cell;
        Position = RoomMap.CenterOf(Cell);
        DeedsLeft = profile.Deeds;
    }

    /// <summary>Its habits.</summary>
    public EntityProfile Profile { get; }

    /// <summary>Which one it is.</summary>
    public EntityKind Kind => Profile.Kind;

    /// <summary>What it is doing.</summary>
    public EntityState State { get; internal set; } = EntityState.Approaching;

    /// <summary>The room it is in.</summary>
    public RoomCoord Room { get; internal set; } = RoomCoord.Home;

    /// <summary>Position in room pixels.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>The object it carries, if any.</summary>
    public StockItem? Carried { get; internal set; }

    /// <summary>0 to 1: how far its work in front of the shelf has come.</summary>
    public float WorkProgress => State == EntityState.Working ? 1f - Timer / Profile.WorkSeconds : 0f;

    /// <summary>The last cell whose center it reached.</summary>
    internal Cell Cell { get; set; }

    /// <summary>The cell it is walking to.</summary>
    internal Cell NextCell { get; set; }

    /// <summary>Where it wants to go in the current room.</summary>
    internal Cell Goal { get; set; }

    /// <summary>The shelf it is interested in.</summary>
    internal Shelf? TargetShelf { get; set; }

    /// <summary>Counts down work or dizziness.</summary>
    internal float Timer { get; set; }

    /// <summary>The door it leaves by.</summary>
    internal Side Exit { get; set; }

    /// <summary>Rooms it still crosses before hiding the object.</summary>
    internal int RoomsLeft { get; set; }

    /// <summary>Objects it still wants to touch.</summary>
    internal int DeedsLeft { get; set; }

    /// <summary>Distance walked since the last packing peanut fell.</summary>
    internal float CrumbDistance { get; set; }
}

/// <summary>A packing peanut left behind by the Borrower: the trail to a stolen object.</summary>
/// <param name="Room">Which room.</param>
/// <param name="Position">Where.</param>
/// <param name="ExpiresAt">Time of the shift when somebody sweeps it away.</param>
public readonly record struct Crumb(RoomCoord Room, Vector2 Position, float ExpiresAt);

using System.Numerics;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Core.Events;

/// <summary>Why nothing happened when the player pressed a button.</summary>
public enum DenialReason
{
    /// <summary>Both hands are busy.</summary>
    HandsFull,

    /// <summary>The object has no label yet.</summary>
    NeedsLabel,

    /// <summary>The label belongs to another shelf.</summary>
    WrongShelf,

    /// <summary>The shelf has no room.</summary>
    ShelfFull,

    /// <summary>Nobody ordered what the player holds.</summary>
    NoSuchOrder,

    /// <summary>The object is damaged: it must be repaired at the desk.</summary>
    NeedsRepair,

    /// <summary>There is no tape left.</summary>
    NoTape,
}

/// <summary>A second of the countdown before the shift starts (3, 2, 1).</summary>
/// <param name="SecondsLeft">Number shown.</param>
public readonly record struct CountdownTicked(int SecondsLeft);

/// <summary>The shift starts.</summary>
public readonly record struct ShiftStarted;

/// <summary>One of the last ten seconds went by.</summary>
/// <param name="SecondsLeft">Whole seconds left.</param>
public readonly record struct ClosingTimeTicked(int SecondsLeft);

/// <summary>The manager walked into another room.</summary>
/// <param name="Room">The new room.</param>
public readonly record struct RoomEntered(RoomCoord Room);

/// <summary>An object appeared somewhere in the corridors.</summary>
/// <param name="Room">Where.</param>
public readonly record struct ItemAppeared(RoomCoord Room);

/// <summary>The manager picked an object up from the floor.</summary>
/// <param name="Position">Where.</param>
public readonly record struct ItemPickedUp(Vector2 Position);

/// <summary>The manager wrote a label.</summary>
/// <param name="Label">What was written, right or wrong.</param>
public readonly record struct ItemLabeled(Category Label);

/// <summary>A damaged object was taped back together.</summary>
public readonly record struct ItemRepaired;

/// <summary>An object was put on its shelf.</summary>
/// <param name="Category">Which shelf.</param>
public readonly record struct ItemStored(Category Category);

/// <summary>An object was taken from a shelf.</summary>
/// <param name="Category">Which shelf.</param>
public readonly record struct ItemTaken(Category Category);

/// <summary>A new order arrived.</summary>
/// <param name="Category">What is needed.</param>
public readonly record struct OrderPlaced(Category Category);

/// <summary>An order was delivered.</summary>
/// <param name="Filled">Orders delivered so far.</param>
public readonly record struct OrderFilled(int Filled);

/// <summary>The customer sent an object back: its label was wrong.</summary>
public readonly record struct OrderReturned;

/// <summary>An order expired.</summary>
/// <param name="Category">What was needed.</param>
/// <param name="Complaints">Complaints so far.</param>
public readonly record struct OrderMissed(Category Category, int Complaints);

/// <summary>An entity walked into the storeroom.</summary>
/// <param name="Kind">Which one.</param>
/// <param name="From">Through which door.</param>
public readonly record struct EntityArrived(EntityKind Kind, Side From);

/// <summary>The Borrower left the storeroom with an object.</summary>
/// <param name="To">Through which door.</param>
public readonly record struct ItemStolen(Side To);

/// <summary>The Rearranger moved an object to the wrong shelf.</summary>
/// <param name="To">Which shelf.</param>
public readonly record struct ItemMisplaced(Category To);

/// <summary>The Gnawer damaged an object.</summary>
/// <param name="Shelf">On which shelf.</param>
public readonly record struct ItemGnawed(Category Shelf);

/// <summary>The manager used the stamp.</summary>
/// <param name="Position">Where.</param>
/// <param name="Hits">Entities that got a "DENIED".</param>
public readonly record struct StampUsed(Vector2 Position, int Hits);

/// <summary>An entity was stopped, by the stamp or by the hand on its shoulder.</summary>
/// <param name="Kind">Which one.</param>
/// <param name="Position">Where.</param>
/// <param name="DroppedItem">True if it was carrying something.</param>
public readonly record struct EntityStopped(EntityKind Kind, Vector2 Position, bool DroppedItem);

/// <summary>A piece of tape was stuck to the floor.</summary>
/// <param name="Position">Where.</param>
public readonly record struct TapePlaced(Vector2 Position);

/// <summary>The player asked for something impossible and deserves to know why.</summary>
/// <param name="Reason">Why nothing happened.</param>
public readonly record struct ActionDenied(DenialReason Reason);

/// <summary>The lights went out or came back.</summary>
/// <param name="IsDark">True when they go out.</param>
public readonly record struct BlackoutChanged(bool IsDark);

/// <summary>The corridors moved.</summary>
public readonly record struct HallsShifted;

/// <summary>An impossible copy appeared on a shelf.</summary>
/// <param name="Shelf">Which shelf.</param>
public readonly record struct ItemDuplicated(Category Shelf);

/// <summary>The shift is over.</summary>
/// <param name="Result">Final numbers.</param>
public readonly record struct ShiftEnded(ShiftResult Result);

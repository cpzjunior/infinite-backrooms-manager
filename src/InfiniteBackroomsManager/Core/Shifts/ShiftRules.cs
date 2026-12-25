using System;
using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>
/// Every number of a shift. It is immutable: a career shift or a quick shift is this record
/// changed with <c>with</c>, so nobody can alter the rules halfway by accident.
/// Intervals of 0 mean "never".
/// </summary>
public sealed record ShiftRules
{
    /// <summary>The rules of a calm day. Every shift starts from here.</summary>
    public static readonly ShiftRules Default = new();

    /// <summary>Length of the shift.</summary>
    public float DurationSeconds { get; init; } = 150f;

    /// <summary>Orders to deliver to pass (first star).</summary>
    public int OrdersRequired { get; init; } = 3;

    /// <summary>Objects correctly stored at the end for the second star.</summary>
    public int StockTarget { get; init; } = 5;

    /// <summary>Expired orders that get the manager fired.</summary>
    public int MaxComplaints { get; init; } = 3;

    /// <summary>Categories in use, from 2 to 5 (the first ones of <see cref="Category"/>).</summary>
    public int CategoryCount { get; init; } = 3;

    /// <summary>True if management shuffled the priority of the manual.</summary>
    public bool ShuffledManual { get; init; }

    /// <summary>0 to 1: how often an object shows a misleading second symptom.</summary>
    public float SecondSymptomChance { get; init; }

    /// <summary>Objects already stored at the start.</summary>
    public int StartingStock { get; init; } = 3;

    /// <summary>Seconds between two objects appearing in the corridors.</summary>
    public float ItemIntervalSeconds { get; init; } = 9f;

    /// <summary>Most objects lying around; no more appear above this.</summary>
    public int MaxLoose { get; init; } = 7;

    /// <summary>Farthest room where objects appear, in rooms from the storeroom.</summary>
    public int ItemRange { get; init; } = 1;

    /// <summary>When the first order arrives.</summary>
    public float FirstOrderSeconds { get; init; } = 10f;

    /// <summary>Seconds between two orders.</summary>
    public float OrderIntervalSeconds { get; init; } = 20f;

    /// <summary>Time to deliver an order.</summary>
    public float OrderSeconds { get; init; } = 60f;

    /// <summary>0 to 1: how often neighboring rooms have a door besides the way home.</summary>
    public float ShortcutChance { get; init; } = 0.45f;

    /// <summary>0 to 1: how many signs tell the truth.</summary>
    public float SignReliability { get; init; } = 1f;

    /// <summary>Pieces of tape at the start.</summary>
    public int Tape { get; init; } = 6;

    /// <summary>Speed of the manager, in room pixels per second.</summary>
    public float PlayerSpeed { get; init; } = 250f;

    /// <summary>Seconds before the stamp can be used again.</summary>
    public float StampCooldownSeconds { get; init; } = 3.5f;

    /// <summary>Reach of the stamp, in room pixels.</summary>
    public float StampRadius { get; init; } = 95f;

    /// <summary>Entities that visit the storeroom, picked at random with equal chances.</summary>
    public IReadOnlyList<EntityKind> Entities { get; init; } = Array.Empty<EntityKind>();

    /// <summary>Seconds between two visits.</summary>
    public float EntityIntervalSeconds { get; init; } = 24f;

    /// <summary>Most entities at the same time.</summary>
    public int MaxEntities { get; init; } = 1;

    /// <summary>Multiplies the speed of every entity.</summary>
    public float EntitySpeedFactor { get; init; } = 1f;

    /// <summary>Seconds between two blackouts.</summary>
    public float BlackoutIntervalSeconds { get; init; }

    /// <summary>Length of a blackout.</summary>
    public float BlackoutSeconds { get; init; } = 14f;

    /// <summary>Seconds between two shifts of the corridors.</summary>
    public float HallShiftIntervalSeconds { get; init; }

    /// <summary>Seconds between two impossible copies.</summary>
    public float DuplicateIntervalSeconds { get; init; }

    /// <summary>The categories in use.</summary>
    public IEnumerable<Category> Categories => Enum.GetValues<Category>().Take(CategoryCount);
}

/// <summary>Why a shift ended.</summary>
public enum EndCause
{
    /// <summary>The clock ran out.</summary>
    ClockedOut,

    /// <summary>Too many complaints.</summary>
    Fired,
}

/// <summary>The final numbers of a shift.</summary>
/// <param name="Cause">Why it ended.</param>
/// <param name="Delivered">Orders delivered.</param>
/// <param name="OrdersRequired">Orders needed to pass.</param>
/// <param name="StockTarget">Correct objects needed for the second star.</param>
/// <param name="Complaints">Orders that expired.</param>
/// <param name="Audit">What the auditors found.</param>
public readonly record struct ShiftResult(EndCause Cause, int Delivered, int OrdersRequired, int StockTarget, int Complaints, AuditReport Audit)
{
    /// <summary>First star: the orders were delivered. Without it, there are no others.</summary>
    public bool Passed => Cause == EndCause.ClockedOut && Delivered >= OrdersRequired;

    /// <summary>Second star: enough objects on the right shelves.</summary>
    public bool StockedStar => Passed && Audit.Correct >= StockTarget;

    /// <summary>Third star: the shelves match the register exactly.</summary>
    public bool CleanStar => Passed && Audit.Discrepancies == 0;

    /// <summary>Stars earned, from 0 to 3.</summary>
    public int Stars => (Passed ? 1 : 0) + (StockedStar ? 1 : 0) + (CleanStar ? 1 : 0);

    /// <summary>
    /// Score, never negative: 100 per delivery and 40 per correct object, minus 40 per discrepancy
    /// and 60 per complaint.
    /// </summary>
    public int Points => Math.Max(0, Delivered * 100 + Audit.Correct * 40 - Audit.Discrepancies * 40 - Complaints * 60);
}

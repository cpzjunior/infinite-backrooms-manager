using System;
using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Core.Entities;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>The ten shifts of the career, in order.</summary>
public enum ShiftId
{
    /// <summary>The basics: pick up, catalog, store, deliver.</summary>
    FirstDay,

    /// <summary>A fourth category and rooms farther away.</summary>
    HummingHall,

    /// <summary>The Borrower.</summary>
    LostAndFound,

    /// <summary>Objects with two symptoms and a revised manual.</summary>
    NewManual,

    /// <summary>Blackouts.</summary>
    PowerSaving,

    /// <summary>The Rearranger.</summary>
    TidyNeighbor,

    /// <summary>The corridors shift and the signs lie.</summary>
    MovingWalls,

    /// <summary>The Gnawer.</summary>
    LunchBreak,

    /// <summary>Impossible copies and the fifth category.</summary>
    CarbonCopy,

    /// <summary>Everything at once.</summary>
    GrandAudit,
}

/// <summary>A shift of the career.</summary>
/// <param name="Id">Which one.</param>
/// <param name="StarsToUnlock">Total stars needed to open it.</param>
/// <param name="Rules">Its rules.</param>
public sealed record ShiftDefinition(ShiftId Id, int StarsToUnlock, ShiftRules Rules);

/// <summary>
/// The career as data. Each shift adds one idea to the ones before it; a new shift is a new entry
/// here plus its texts, without touching the rules.
/// </summary>
public static class ShiftCatalog
{
    /// <summary>Stars a single shift can give.</summary>
    public const int StarsPerShift = 3;

    /// <summary>Every shift, in career order.</summary>
    public static readonly IReadOnlyList<ShiftDefinition> All = new[]
    {
        new ShiftDefinition(ShiftId.FirstDay, 0, ShiftRules.Default with
        {
            DurationSeconds = 120f,
            OrdersRequired = 2,
            StockTarget = 4,
            OrderIntervalSeconds = 24f,
            OrderSeconds = 75f,
        }),
        new ShiftDefinition(ShiftId.HummingHall, 1, ShiftRules.Default with
        {
            OrdersRequired = 4,
            StockTarget = 4,
            CategoryCount = 4,
            ItemRange = 2,
            StartingStock = 4,
        }),
        new ShiftDefinition(ShiftId.LostAndFound, 2, ShiftRules.Default with
        {
            OrdersRequired = 5,
            StockTarget = 6,
            CategoryCount = 4,
            StartingStock = 6,
            Entities = new[] { EntityKind.Borrower },
        }),
        new ShiftDefinition(ShiftId.NewManual, 3, ShiftRules.Default with
        {
            OrdersRequired = 5,
            StockTarget = 4,
            CategoryCount = 4,
            StartingStock = 4,
            ItemRange = 2,
            ShuffledManual = true,
            SecondSymptomChance = 0.6f,
            Entities = new[] { EntityKind.Borrower },
            EntityIntervalSeconds = 32f,
        }),
        new ShiftDefinition(ShiftId.PowerSaving, 5, ShiftRules.Default with
        {
            DurationSeconds = 165f,
            OrdersRequired = 6,
            StockTarget = 4,
            CategoryCount = 4,
            StartingStock = 5,
            ItemRange = 2,
            SecondSymptomChance = 0.3f,
            Entities = new[] { EntityKind.Borrower },
            BlackoutIntervalSeconds = 32f,
        }),
        new ShiftDefinition(ShiftId.TidyNeighbor, 7, ShiftRules.Default with
        {
            DurationSeconds = 165f,
            OrdersRequired = 6,
            StockTarget = 7,
            CategoryCount = 4,
            StartingStock = 7,
            ShuffledManual = true,
            SecondSymptomChance = 0.4f,
            Entities = new[] { EntityKind.Rearranger },
            EntityIntervalSeconds = 22f,
        }),
        new ShiftDefinition(ShiftId.MovingWalls, 9, ShiftRules.Default with
        {
            DurationSeconds = 180f,
            OrdersRequired = 6,
            StockTarget = 3,
            CategoryCount = 4,
            StartingStock = 5,
            ItemRange = 3,
            SignReliability = 0.6f,
            Tape = 10,
            SecondSymptomChance = 0.3f,
            Entities = new[] { EntityKind.Borrower },
            EntityIntervalSeconds = 30f,
            HallShiftIntervalSeconds = 25f,
        }),
        new ShiftDefinition(ShiftId.LunchBreak, 11, ShiftRules.Default with
        {
            DurationSeconds = 180f,
            OrdersRequired = 7,
            StockTarget = 7,
            CategoryCount = 4,
            StartingStock = 7,
            Tape = 10,
            ShuffledManual = true,
            SecondSymptomChance = 0.4f,
            Entities = new[] { EntityKind.Gnawer, EntityKind.Borrower },
            EntityIntervalSeconds = 22f,
        }),
        new ShiftDefinition(ShiftId.CarbonCopy, 13, ShiftRules.Default with
        {
            DurationSeconds = 180f,
            OrdersRequired = 7,
            StockTarget = 8,
            CategoryCount = 5,
            StartingStock = 8,
            ItemRange = 2,
            Tape = 8,
            ShuffledManual = true,
            SecondSymptomChance = 0.5f,
            Entities = new[] { EntityKind.Rearranger, EntityKind.Borrower },
            EntityIntervalSeconds = 28f,
            DuplicateIntervalSeconds = 28f,
        }),
        new ShiftDefinition(ShiftId.GrandAudit, 15, ShiftRules.Default with
        {
            DurationSeconds = 210f,
            OrdersRequired = 8,
            StockTarget = 8,
            CategoryCount = 5,
            StartingStock = 8,
            ItemRange = 2,
            Tape = 12,
            SignReliability = 0.7f,
            ShuffledManual = true,
            SecondSymptomChance = 0.6f,
            OrderSeconds = 55f,
            Entities = new[] { EntityKind.Borrower, EntityKind.Rearranger, EntityKind.Gnawer },
            EntityIntervalSeconds = 18f,
            MaxEntities = 2,
            BlackoutIntervalSeconds = 50f,
            BlackoutSeconds = 12f,
            HallShiftIntervalSeconds = 40f,
            DuplicateIntervalSeconds = 45f,
        }),
    };

    /// <summary>Stars of the whole career.</summary>
    public static int MaxStars => All.Count * StarsPerShift;

    /// <summary>The definition of a shift.</summary>
    /// <param name="id">Which one.</param>
    public static ShiftDefinition Get(ShiftId id) => All.First(shift => shift.Id == id);

    /// <summary>The shift after another one, or null after the last.</summary>
    /// <param name="id">Which one.</param>
    public static ShiftId? Next(ShiftId id) => id == Enum.GetValues<ShiftId>()[^1] ? null : id + 1;
}

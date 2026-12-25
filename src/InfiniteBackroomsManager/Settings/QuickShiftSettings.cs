using System;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Shifts;

namespace InfiniteBackroomsManager.Settings;

/// <summary>How often entities visit in a quick shift.</summary>
public enum VisitorLevel
{
    /// <summary>Nobody comes.</summary>
    None,

    /// <summary>One now and then.</summary>
    Few,

    /// <summary>As in the career.</summary>
    Normal,

    /// <summary>Two at a time, and faster.</summary>
    Crowded,
}

/// <summary>
/// Choices of the quick shift screen. They never touch the career, otherwise its stars could be
/// earned the easy way.
/// </summary>
public sealed class QuickShiftSettings
{
    /// <summary>Shortest shift, in minutes.</summary>
    public const int MinMinutes = 2;

    /// <summary>Longest shift, in minutes.</summary>
    public const int MaxMinutes = 6;

    /// <summary>Fewest categories.</summary>
    public const int MinCategories = 3;

    /// <summary>Most categories.</summary>
    public const int MaxCategories = 5;

    /// <summary>Farthest distance of the objects, in rooms.</summary>
    public const int MaxRange = 3;

    /// <summary>Length of the shift, in minutes.</summary>
    public int Minutes { get; set; } = 3;

    /// <summary>Categories in use.</summary>
    public int Categories { get; set; } = 4;

    /// <summary>How far away objects appear, in rooms.</summary>
    public int Range { get; set; } = 1;

    /// <summary>How often entities visit.</summary>
    public VisitorLevel Visitors { get; set; } = VisitorLevel.Normal;

    /// <summary>Objects with two symptoms and a shuffled manual.</summary>
    public bool TrickyObjects { get; set; }

    /// <summary>Blackouts, moving corridors, lying signs and impossible copies.</summary>
    public bool Phenomena { get; set; }

    /// <summary>Turns the menu choices into the numbers a shift understands.</summary>
    public ShiftRules ToRules()
    {
        var rules = ShiftRules.Default;
        var duration = Minutes * 60f;

        // The goals follow the length, so a longer shift is not simply an easier one: about two
        // thirds of the orders that will arrive.
        var orders = (duration - rules.FirstOrderSeconds) / rules.OrderIntervalSeconds;
        return rules with
        {
            DurationSeconds = duration,
            OrdersRequired = (int)MathF.Round(orders * 0.65f),
            StockTarget = Categories + 2,
            StartingStock = Categories + 1,
            CategoryCount = Categories,
            ItemRange = Range,
            Tape = 10,
            ShuffledManual = TrickyObjects,
            SecondSymptomChance = TrickyObjects ? 0.5f : 0f,
            Entities = Visitors == VisitorLevel.None ? Array.Empty<EntityKind>() : Enum.GetValues<EntityKind>(),
            EntityIntervalSeconds = Visitors switch
            {
                VisitorLevel.Few => 40f,
                VisitorLevel.Crowded => 14f,
                _ => 24f,
            },
            MaxEntities = Visitors == VisitorLevel.Crowded ? 2 : 1,
            EntitySpeedFactor = Visitors == VisitorLevel.Crowded ? 1.15f : 1f,
            SignReliability = Phenomena ? 0.7f : 1f,
            BlackoutIntervalSeconds = Phenomena ? 45f : 0f,
            HallShiftIntervalSeconds = Phenomena ? 35f : 0f,
            DuplicateIntervalSeconds = Phenomena ? 40f : 0f,
        };
    }

    /// <summary>Brings every value back into its valid range.</summary>
    public void Sanitize()
    {
        Minutes = Math.Clamp(Minutes, MinMinutes, MaxMinutes);
        Categories = Math.Clamp(Categories, MinCategories, MaxCategories);
        Range = Math.Clamp(Range, 1, MaxRange);
        Visitors = Enum.IsDefined(Visitors) ? Visitors : VisitorLevel.Normal;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>The best a player has done on one shift.</summary>
public sealed class ShiftRecord
{
    /// <summary>Most stars earned in a single try (0 to 3).</summary>
    public int Stars { get; set; }

    /// <summary>Best score.</summary>
    public int BestPoints { get; set; }

    /// <summary>How many times the player tried.</summary>
    public int Attempts { get; set; }
}

/// <summary>What a finished shift changed in the career.</summary>
/// <param name="NewBest">True if the score beat the record.</param>
/// <param name="Unlocked">Shifts opened by the new stars.</param>
public sealed record CareerUpdate(bool NewBest, IReadOnlyList<ShiftId> Unlocked);

/// <summary>
/// The career, saved as JSON. Shifts open when the total of stars reaches their requirement, so
/// a player stuck on one can go back and polish an earlier one instead.
/// </summary>
public sealed class CareerProgress
{
    /// <summary>Records per shift; a missing entry means never played.</summary>
    public Dictionary<ShiftId, ShiftRecord> Records { get; set; } = new();

    /// <summary>Sum of the best stars of every shift.</summary>
    public int TotalStars => Records.Values.Sum(record => record.Stars);

    /// <summary>Record of a shift (an empty one if never played).</summary>
    /// <param name="shift">Which shift.</param>
    public ShiftRecord RecordOf(ShiftId shift) => Records.TryGetValue(shift, out var record) ? record : new ShiftRecord();

    /// <summary>True if the shift can be played.</summary>
    /// <param name="shift">Which shift.</param>
    public bool IsUnlocked(ShiftId shift) => TotalStars >= ShiftCatalog.Get(shift).StarsToUnlock;

    /// <summary>Stores a result and reports what changed.</summary>
    /// <param name="shift">Shift played.</param>
    /// <param name="result">How it went.</param>
    public CareerUpdate Record(ShiftId shift, ShiftResult result)
    {
        var locked = ShiftCatalog.All.Select(definition => definition.Id).Where(id => !IsUnlocked(id)).ToList();
        var record = RecordOf(shift);
        Records[shift] = record;

        var newBest = result.Points > record.BestPoints;
        record.Attempts++;
        record.Stars = Math.Max(record.Stars, result.Stars);
        record.BestPoints = Math.Max(record.BestPoints, result.Points);
        return new CareerUpdate(newBest, locked.Where(IsUnlocked).ToList());
    }

    /// <summary>Fixes values that may have been edited by hand or saved by an older version.</summary>
    public void Sanitize()
    {
        Records = (Records ?? new Dictionary<ShiftId, ShiftRecord>())
            .Where(pair => Enum.IsDefined(pair.Key) && pair.Value is not null)
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var record in Records.Values)
        {
            record.Stars = Math.Clamp(record.Stars, 0, ShiftCatalog.StarsPerShift);
            record.BestPoints = Math.Max(0, record.BestPoints);
            record.Attempts = Math.Max(0, record.Attempts);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>The best the player did in a shift.</summary>
public sealed class ShiftRecord
{
    /// <summary>Best stars, from 0 to 3.</summary>
    public int Stars { get; set; }

    /// <summary>Times it was played to the end, one way or the other.</summary>
    public int Attempts { get; set; }
}

/// <summary>The saved career: one record per shift.</summary>
public sealed class CareerProgress
{
    /// <summary>Records of the shifts already played.</summary>
    public Dictionary<ShiftId, ShiftRecord> Records { get; set; } = new();

    /// <summary>Stars of the whole career.</summary>
    public int TotalStars => Records.Values.Sum(record => record.Stars);

    /// <summary>The record of a shift; an empty one if it was never played.</summary>
    /// <param name="shift">Which one.</param>
    public ShiftRecord RecordOf(ShiftId shift) => Records.TryGetValue(shift, out var record) ? record : new ShiftRecord();

    /// <summary>A shift opens when the one before it was passed. The first one is always open.</summary>
    /// <param name="shift">Which one.</param>
    public bool IsUnlocked(ShiftId shift) => shift == ShiftCatalog.All[0].Id || RecordOf(shift - 1).Stars > 0;

    /// <summary>Writes down a finished shift. Only the best result counts.</summary>
    /// <param name="shift">Which one.</param>
    /// <param name="stars">Stars earned; 0 if the manager was fired.</param>
    public void Record(ShiftId shift, int stars)
    {
        var record = RecordOf(shift);
        Records[shift] = record;
        record.Attempts++;
        record.Stars = Math.Max(record.Stars, Math.Clamp(stars, 0, ShiftCatalog.StarsPerShift));
    }

    /// <summary>Repairs a save that was edited by hand or by something else.</summary>
    public void Sanitize()
    {
        Records = (Records ?? new Dictionary<ShiftId, ShiftRecord>())
            .Where(pair => Enum.IsDefined(pair.Key) && pair.Value is not null)
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var record in Records.Values)
        {
            record.Stars = Math.Clamp(record.Stars, 0, ShiftCatalog.StarsPerShift);
            record.Attempts = Math.Max(0, record.Attempts);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace InfiniteBackroomsManager.Core.Shifts;

/// <summary>The eight shifts of the career, in order.</summary>
public enum ShiftId
{
    /// <summary>Creatures want the mug.</summary>
    FirstDay,

    /// <summary>Phones, and a hallway at the end of the line.</summary>
    CallCenter,

    /// <summary>Employees and objects that are not what they say.</summary>
    NewHires,

    /// <summary>Chairs in the dark.</summary>
    Furniture,

    /// <summary>The first fire.</summary>
    FireDrill,

    /// <summary>The building moves its own walls.</summary>
    Renovation,

    /// <summary>A meeting that could have been an e-mail.</summary>
    MeetingDay,

    /// <summary>Everything at its hardest, and both bosses.</summary>
    GrandAudit,
}

/// <summary>One minigame of a shift.</summary>
/// <param name="Id">Which one.</param>
/// <param name="Level">Difficulty: 0 or 1.</param>
public readonly record struct Round(MinigameId Id, int Level);

/// <summary>What a shift is made of: the minigames and then the bosses.</summary>
/// <param name="Rounds">Everything, in order.</param>
public sealed record ShiftPlan(IReadOnlyList<Round> Rounds);

/// <summary>A shift of the career.</summary>
/// <param name="Id">Which one.</param>
/// <param name="Plan">Its minigames.</param>
public sealed record ShiftDefinition(ShiftId Id, ShiftPlan Plan);

/// <summary>
/// The career as data. A minigame is always easy the first time it shows up; a new shift is a new
/// entry here plus its two texts, without touching the rules.
/// </summary>
public static class ShiftCatalog
{
    /// <summary>Stars a single shift can give.</summary>
    public const int StarsPerShift = 3;

    /// <summary>Every shift, in career order.</summary>
    public static readonly IReadOnlyList<ShiftDefinition> All = new[]
    {
        Shift(ShiftId.FirstDay, (MinigameId.Invasion, 0), (MinigameId.Copier, 0)),
        Shift(ShiftId.CallCenter, (MinigameId.Phone, 0), (MinigameId.Hallway, 0), (MinigameId.Demon, 0)),
        Shift(ShiftId.NewHires, (MinigameId.Elevator, 0), (MinigameId.Impostor, 0), (MinigameId.Copier, 0)),
        Shift(ShiftId.Furniture, (MinigameId.Chairs, 0), (MinigameId.Blackout, 0), (MinigameId.Demon, 0)),
        Shift(ShiftId.FireDrill, (MinigameId.Fire, 0), (MinigameId.Invasion, 1), (MinigameId.Copier, 1)),
        Shift(ShiftId.Renovation, (MinigameId.Maze, 0), (MinigameId.Impostor, 1), (MinigameId.Chairs, 1), (MinigameId.Demon, 1)),
        Shift(ShiftId.MeetingDay, (MinigameId.Meeting, 0), (MinigameId.Elevator, 1), (MinigameId.Hallway, 1), (MinigameId.Copier, 1)),
        Shift(ShiftId.GrandAudit, (MinigameId.Fire, 1), (MinigameId.Blackout, 1), (MinigameId.Meeting, 1), (MinigameId.Demon, 1), (MinigameId.Copier, 1)),
    };

    /// <summary>Stars of the whole career.</summary>
    public static int MaxStars => All.Count * StarsPerShift;

    /// <summary>The definition of a shift.</summary>
    /// <param name="id">Which one.</param>
    public static ShiftDefinition Get(ShiftId id) => All.First(shift => shift.Id == id);

    /// <summary>The shift after another one, or null after the last.</summary>
    /// <param name="id">Which one.</param>
    public static ShiftId? Next(ShiftId id) => id == All[^1].Id ? null : id + 1;

    private static ShiftDefinition Shift(ShiftId id, params (MinigameId Id, int Level)[] rounds) =>
        new(id, new ShiftPlan(rounds.Select(round => new Round(round.Id, round.Level)).ToArray()));
}

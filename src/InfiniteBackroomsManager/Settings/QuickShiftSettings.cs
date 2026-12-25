using System;
using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Core.Shifts;

namespace InfiniteBackroomsManager.Settings;

/// <summary>What the player chose on the quick shift screen. Saved with the settings.</summary>
public sealed class QuickShiftSettings
{
    /// <summary>Most minigames in a draw.</summary>
    public const int MaxCount = 3;

    /// <summary>The minigame to play, or null to draw them.</summary>
    public MinigameId? Minigame { get; set; }

    /// <summary>Minigames to draw. It only matters when none was chosen.</summary>
    public int Count { get; set; } = 2;

    /// <summary>True for the hard version.</summary>
    public bool IsHard { get; set; }

    /// <summary>True to end with a boss.</summary>
    public bool HasBoss { get; set; } = true;

    /// <summary>Turns the choices into a shift.</summary>
    /// <param name="deck">Where drawn minigames and bosses come from.</param>
    /// <returns>The minigames in order.</returns>
    public ShiftPlan ToPlan(MinigameDeck deck)
    {
        var ids = new List<MinigameId>();
        if (Minigame is { } chosen)
        {
            ids.Add(chosen);
        }
        else
        {
            ids.AddRange(deck.Deal(Count));
        }

        // Whoever chose a boss already has one.
        if (HasBoss && !Minigames.IsBoss(ids[^1]))
        {
            ids.Add(deck.NextBoss());
        }

        return new ShiftPlan(ids.Select(id => new Round(id, IsHard ? 1 : 0)).ToArray());
    }

    /// <summary>Repairs values that a hand-edited file may have.</summary>
    public void Sanitize()
    {
        Minigame = Minigame is { } id && Enum.IsDefined(id) ? id : null;
        Count = Math.Clamp(Count, 1, MaxCount);
    }
}

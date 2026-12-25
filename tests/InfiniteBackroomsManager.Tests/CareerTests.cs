using System;
using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Settings;
using Xunit;

namespace InfiniteBackroomsManager.Tests;

public class CareerTests
{
    [Fact]
    public void Passing_a_shift_opens_the_next_one_and_only_the_best_result_counts()
    {
        var career = new CareerProgress();
        Assert.True(career.IsUnlocked(ShiftId.FirstDay));
        Assert.False(career.IsUnlocked(ShiftId.CallCenter));

        career.Record(ShiftId.FirstDay, 0);
        Assert.False(career.IsUnlocked(ShiftId.CallCenter));

        career.Record(ShiftId.FirstDay, 3);
        career.Record(ShiftId.FirstDay, 1);

        Assert.True(career.IsUnlocked(ShiftId.CallCenter));
        Assert.False(career.IsUnlocked(ShiftId.NewHires));
        Assert.Equal(3, career.TotalStars);
        Assert.Equal(3, career.RecordOf(ShiftId.FirstDay).Attempts);
    }

    [Fact]
    public void The_catalog_is_complete()
    {
        Assert.Equal(Enum.GetValues<ShiftId>(), ShiftCatalog.All.Select(shift => shift.Id));
        Assert.Null(ShiftCatalog.Next(ShiftId.GrandAudit));
        foreach (var shift in ShiftCatalog.All)
        {
            var bosses = shift.Plan.Rounds.SkipWhile(round => !Minigames.IsBoss(round.Id)).ToArray();

            Assert.InRange(shift.Plan.Rounds.Count - bosses.Length, 1, 3);
            Assert.Equal(shift.Id == ShiftId.GrandAudit ? 2 : 1, bosses.Length);
            Assert.All(bosses, round => Assert.True(Minigames.IsBoss(round.Id)));
        }

        // The career shows everything the game has.
        Assert.Equal(Enum.GetValues<MinigameId>().Length, ShiftCatalog.All.SelectMany(shift => shift.Plan.Rounds).Select(round => round.Id).Distinct().Count());
    }

    [Fact]
    public void A_minigame_is_easy_the_first_time_and_bosses_take_turns()
    {
        var seen = new HashSet<MinigameId>();
        var bosses = new List<MinigameId>();
        foreach (var round in ShiftCatalog.All.SelectMany(shift => shift.Plan.Rounds))
        {
            Assert.True(!seen.Add(round.Id) || round.Level == 0, $"{round.Id} starts too hard.");
            if (Minigames.IsBoss(round.Id))
            {
                bosses.Add(round.Id);
            }
        }

        Assert.DoesNotContain(bosses.Zip(bosses.Skip(1)), pair => pair.First == pair.Second);
    }

    [Fact]
    public void Broken_saves_are_repaired()
    {
        var career = new CareerProgress();
        career.Records[ShiftId.FirstDay] = new ShiftRecord { Stars = 99, Attempts = -1 };
        career.Records[(ShiftId)77] = new ShiftRecord();

        career.Sanitize();

        Assert.Equal(3, career.TotalStars);
        Assert.Single(career.Records);
        Assert.Equal(0, career.RecordOf(ShiftId.FirstDay).Attempts);
    }

    [Fact]
    public void Quick_shift_choices_become_a_plan()
    {
        var deck = new MinigameDeck(1);
        MinigameId[] Ids(QuickShiftSettings quick) => quick.ToPlan(deck).Rounds.Select(round => round.Id).ToArray();

        var drawn = Ids(new QuickShiftSettings { Count = 3 });
        Assert.Equal(4, drawn.Length);
        Assert.True(Minigames.IsBoss(drawn[^1]));

        Assert.Equal(new[] { MinigameId.Maze }, Ids(new QuickShiftSettings { Minigame = MinigameId.Maze, HasBoss = false, Count = 3 }));
        Assert.Equal(new[] { MinigameId.Demon }, Ids(new QuickShiftSettings { Minigame = MinigameId.Demon, HasBoss = true }));
        Assert.All(new QuickShiftSettings { IsHard = true }.ToPlan(deck).Rounds, round => Assert.Equal(1, round.Level));
    }

    [Fact]
    public void Quick_shifts_show_every_minigame_before_repeating()
    {
        for (var seed = 0; seed < 30; seed++)
        {
            var deck = new MinigameDeck(seed);
            var hands = Enumerable.Range(0, 10).Select(_ => deck.Deal(3)).ToArray();

            Assert.All(hands, hand => Assert.Equal(3, hand.Distinct().Count()));
            Assert.Equal(Minigames.Common.Count, hands.SelectMany(hand => hand).Take(Minigames.Common.Count).Distinct().Count());
            Assert.NotEqual(deck.NextBoss(), deck.NextBoss());
        }
    }
}

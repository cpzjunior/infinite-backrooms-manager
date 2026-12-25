using System;
using System.Linq;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;
using InfiniteBackroomsManager.Settings;
using Xunit;

namespace InfiniteBackroomsManager.Tests;

public class CareerTests
{
    private static ShiftResult Result(int delivered = 5, int correct = 9, int missing = 0, EndCause cause = EndCause.ClockedOut) =>
        new(cause, delivered, 4, 6, 0, new AuditReport(correct, 0, 0, 0, missing));

    [Fact]
    public void Stars_ask_for_orders_stock_and_a_clean_audit()
    {
        Assert.Equal(3, Result().Stars);
        Assert.Equal(2, Result(missing: 1).Stars);
        Assert.Equal(2, Result(correct: 5).Stars);
        Assert.Equal(0, Result(delivered: 3).Stars);
        Assert.Equal(0, Result(cause: EndCause.Fired).Stars);
    }

    [Fact]
    public void Points_follow_the_documented_example()
    {
        var result = new ShiftResult(EndCause.ClockedOut, 6, 4, 6, 1, new AuditReport(7, 1, 0, 0, 1));

        Assert.Equal(600 + 280 - 80 - 60, result.Points);
        Assert.Equal(0, new ShiftResult(EndCause.Fired, 0, 4, 6, 3, default).Points);
    }

    [Fact]
    public void The_career_keeps_the_best_result_and_opens_shifts()
    {
        var career = new CareerProgress();
        Assert.True(career.IsUnlocked(ShiftId.FirstDay));
        Assert.False(career.IsUnlocked(ShiftId.HummingHall));

        var update = career.Record(ShiftId.FirstDay, Result());
        career.Record(ShiftId.FirstDay, Result(delivered: 1));

        Assert.Equal(new[] { ShiftId.HummingHall, ShiftId.LostAndFound, ShiftId.NewManual }, update.Unlocked);
        Assert.Equal(3, career.TotalStars);
        Assert.Equal(2, career.RecordOf(ShiftId.FirstDay).Attempts);
    }

    [Fact]
    public void The_catalog_is_complete_and_can_be_finished()
    {
        Assert.Equal(Enum.GetValues<ShiftId>(), ShiftCatalog.All.Select(shift => shift.Id));
        for (var i = 0; i < ShiftCatalog.All.Count; i++)
        {
            // Two stars in every earlier shift must always be enough.
            Assert.True(ShiftCatalog.All[i].StarsToUnlock <= i * 2, $"{ShiftCatalog.All[i].Id} asks for too many stars.");
        }
    }

    [Fact]
    public void Every_goal_is_possible_on_paper()
    {
        foreach (var rules in ShiftCatalog.All.Select(shift => shift.Rules).Append(new QuickShiftSettings().ToRules()))
        {
            var orders = 1 + (int)((rules.DurationSeconds - rules.FirstOrderSeconds) / rules.OrderIntervalSeconds);

            Assert.True(rules.OrdersRequired < orders, "Not enough orders arrive.");
            Assert.True(rules.StartingStock <= rules.CategoryCount * Shelf.Capacity);
            Assert.True(rules.StockTarget <= rules.CategoryCount * Shelf.Capacity);
        }
    }

    [Fact]
    public void Broken_saves_are_repaired()
    {
        var career = new CareerProgress();
        career.Records[ShiftId.FirstDay] = new ShiftRecord { Stars = 99, BestPoints = -5, Attempts = -1 };
        career.Records[(ShiftId)77] = new ShiftRecord();

        career.Sanitize();

        Assert.Equal(3, career.TotalStars);
        Assert.Single(career.Records);
        Assert.Equal(0, career.RecordOf(ShiftId.FirstDay).BestPoints);
    }

    [Theory]
    [InlineData(VisitorLevel.None, 0)]
    [InlineData(VisitorLevel.Crowded, 3)]
    public void Quick_shift_choices_become_rules(VisitorLevel visitors, int kinds)
    {
        var rules = new QuickShiftSettings { Minutes = 5, Categories = 5, Visitors = visitors, TrickyObjects = true, Phenomena = true }.ToRules();

        Assert.Equal(300f, rules.DurationSeconds);
        Assert.Equal(5, rules.Categories.Count());
        Assert.Equal(kinds, rules.Entities.Count);
        Assert.True(rules.ShuffledManual);
        Assert.True(rules.HallShiftIntervalSeconds > 0f);
    }
}

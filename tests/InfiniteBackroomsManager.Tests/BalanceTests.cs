using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Simulation;
using Xunit;

namespace InfiniteBackroomsManager.Tests;

/// <summary>
/// Quick versions of the balance simulation (the full one, with 200 shifts per bot, is described in
/// the shifts chapter). They guard the difficulty curve: a "harmless" tweak that makes the first
/// shift hard fails here.
/// </summary>
public class BalanceTests
{
    private const int Runs = 24;

    [Fact]
    public void The_first_shift_is_easy_even_for_the_weak_bot()
    {
        var report = BalanceSimulator.Measure(ShiftCatalog.Get(ShiftId.FirstDay).Rules, BotProfile.Weak, Runs);

        Assert.True(report.PassRate >= 0.9, $"The weak bot passed only {report.PassRate:P0}.");
    }

    [Fact]
    public void Skill_matters_at_the_end_of_the_career()
    {
        var rules = ShiftCatalog.Get(ShiftId.GrandAudit).Rules;
        var weak = BalanceSimulator.Measure(rules, BotProfile.Weak, Runs);
        var medium = BalanceSimulator.Measure(rules, BotProfile.Medium, Runs);
        var strong = BalanceSimulator.Measure(rules, BotProfile.Strong, Runs);

        Assert.InRange(weak.PassRate, 0.05, 0.65);
        Assert.True(strong.PassRate >= 0.7, $"The strong bot passed only {strong.PassRate:P0}.");
        Assert.True(strong.AverageStars > medium.AverageStars + 0.5, $"Strong {strong.AverageStars:F2}, medium {medium.AverageStars:F2}.");
    }

    [Fact]
    public void A_simulated_shift_is_repeatable()
    {
        var rules = ShiftCatalog.Get(ShiftId.CarbonCopy).Rules;

        Assert.Equal(BalanceSimulator.PlayOnce(rules, BotProfile.Medium, 7), BalanceSimulator.PlayOnce(rules, BotProfile.Medium, 7));
    }
}

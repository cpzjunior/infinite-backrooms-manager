using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Shifts;

namespace InfiniteBackroomsManager.Core.Simulation;

/// <summary>Averages of many simulated shifts.</summary>
/// <param name="PassRate">0 to 1: shifts passed.</param>
/// <param name="AverageStars">Stars per shift.</param>
/// <param name="AverageDelivered">Orders delivered per shift.</param>
/// <param name="AverageCorrect">Objects correctly stored at the end.</param>
/// <param name="AverageDiscrepancies">Discrepancies found by the audit.</param>
public sealed record BalanceReport(double PassRate, double AverageStars, double AverageDelivered, double AverageCorrect, double AverageDiscrepancies);

/// <summary>Plays whole shifts without a window, thousands of times faster than a person.</summary>
public static class BalanceSimulator
{
    /// <summary>Plays one shift to the end.</summary>
    /// <param name="rules">Rules of the shift.</param>
    /// <param name="profile">Who plays.</param>
    /// <param name="seed">Seed of the shift and of the bot.</param>
    public static ShiftResult PlayOnce(ShiftRules rules, BotProfile profile, int seed)
    {
        ShiftResult? result = null;
        var events = new EventBus();
        events.Subscribe<ShiftEnded>(ended => result = ended.Result);
        var shift = new WorkShift(rules, events, seed);
        var bot = new ManagerBot(profile, seed);
        while (result is null)
        {
            shift.Update(1f / 60f, bot.GetCommand(shift, 1f / 60f));
        }

        return result.Value;
    }

    /// <summary>Plays many shifts with different seeds.</summary>
    /// <param name="rules">Rules of the shift.</param>
    /// <param name="profile">Who plays.</param>
    /// <param name="runs">How many shifts.</param>
    public static BalanceReport Measure(ShiftRules rules, BotProfile profile, int runs)
    {
        double passed = 0, stars = 0, delivered = 0, correct = 0, discrepancies = 0;
        for (var seed = 0; seed < runs; seed++)
        {
            var result = PlayOnce(rules, profile, seed);
            passed += result.Passed ? 1 : 0;
            stars += result.Stars;
            delivered += result.Delivered;
            correct += result.Audit.Correct;
            discrepancies += result.Audit.Discrepancies;
        }

        return new BalanceReport(passed / runs, stars / runs, delivered / runs, correct / runs, discrepancies / runs);
    }
}

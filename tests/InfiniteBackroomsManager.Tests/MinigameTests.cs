using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using Xunit;

namespace InfiniteBackroomsManager.Tests;

public class MinigameTests
{
    private const float Step = 1f / 60f;

    private static MinigameCommand Toward(Minigame game, Vector2 target, bool stamp = false)
    {
        var delta = target - game.Position;
        return new MinigameCommand(delta.Length() > 1f ? Vector2.Normalize(delta) : Vector2.Zero, stamp);
    }

    private static void WaitUntil(Minigame game, Func<bool> condition)
    {
        for (var i = 0; i < 60 * 90 && !condition(); i++)
        {
            game.Update(Step, default);
        }

        Assert.True(condition());
    }

    private static MinigameShift Shift(params MinigameId[] ids) =>
        new(new EventBus(), 1, new ShiftPlan(ids.Select(id => new Round(id, 0)).ToArray()));

    private static void PlayUntilNext(MinigameShift shift, bool isWon)
    {
        shift.Skip(isWon);
        while (shift.Phase == MinigamePhase.Verdict)
        {
            shift.Update(Step, default);
        }
    }

    [Fact]
    public void A_boss_has_to_be_beaten_and_the_other_one_takes_its_place()
    {
        var shift = Shift(MinigameId.Maze, MinigameId.Copier);
        PlayUntilNext(shift, isWon: true);
        Assert.Equal(MinigameId.Copier, shift.Current.Id);

        PlayUntilNext(shift, isWon: false);
        Assert.Equal(MinigameId.Demon, shift.Current.Id);
        PlayUntilNext(shift, isWon: false);
        Assert.Equal(MinigameId.Copier, shift.Current.Id);
        PlayUntilNext(shift, isWon: true);

        Assert.Equal(MinigamePhase.Finished, shift.Phase);
        Assert.False(shift.IsFired);
        Assert.Equal(1, shift.Stars);
        Assert.Equal(2, shift.Wins);
    }

    [Fact]
    public void With_two_bosses_losing_to_one_only_changes_the_order()
    {
        var shift = Shift(MinigameId.Fire, MinigameId.Demon, MinigameId.Copier);
        PlayUntilNext(shift, isWon: true);
        PlayUntilNext(shift, isWon: false);
        Assert.Equal(MinigameId.Copier, shift.Current.Id);
        PlayUntilNext(shift, isWon: true);
        Assert.Equal(MinigameId.Demon, shift.Current.Id);
        PlayUntilNext(shift, isWon: true);

        Assert.Equal(MinigamePhase.Finished, shift.Phase);
        Assert.Equal(2, shift.Stars);
    }

    [Fact]
    public void A_lost_minigame_does_not_come_back_and_the_third_warning_fires()
    {
        var shift = Shift(MinigameId.Fire, MinigameId.Maze, MinigameId.Phone, MinigameId.Copier);
        PlayUntilNext(shift, isWon: false);
        Assert.Equal(MinigameId.Maze, shift.Current.Id);
        PlayUntilNext(shift, isWon: false);
        PlayUntilNext(shift, isWon: false);

        Assert.Equal(MinigamePhase.Finished, shift.Phase);
        Assert.True(shift.IsFired);
        Assert.Equal(0, shift.Stars);
    }

    [Fact]
    public void A_shift_without_a_boss_ends_after_the_last_minigame()
    {
        var shift = Shift(MinigameId.Fire);
        PlayUntilNext(shift, isWon: false);

        Assert.Equal(MinigamePhase.Finished, shift.Phase);
        Assert.False(shift.IsFired);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void A_shift_without_a_single_win_is_not_approved(bool isWon, bool isPassed)
    {
        var shift = Shift(MinigameId.Fire);
        PlayUntilNext(shift, isWon);

        Assert.False(shift.IsFired);
        Assert.Equal(isPassed, shift.IsPassed);
    }

    [Fact]
    public void Standing_still_never_wins()
    {
        foreach (var id in Enum.GetValues<MinigameId>())
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var game = Minigames.Create(id, seed % 2, new EventBus(), seed);
                WaitUntil(game, () => game.Outcome != MinigameOutcome.Playing);
                Assert.True(game.Outcome == MinigameOutcome.Lost, $"{id} was won by doing nothing.");
            }
        }
    }

    [Fact]
    public void Flames_spread_and_the_stamp_puts_out_all_it_reaches()
    {
        var game = new FireGame(1, new EventBus(), 3);
        var before = game.Flames.Count;
        WaitUntil(game, () => game.Flames.Count > before + 4);

        var target = game.Flames.OrderByDescending(flame => game.Flames.Count(other => Vector2.Distance(other.Position, flame.Position) < 80f)).First();
        for (var i = 0; i < 600 && game.Flames.Contains(target); i++)
        {
            game.Update(Step, Toward(game, target.Position, Vector2.Distance(game.Position, target.Position) < 20f));
        }

        Assert.True(game.Stamped >= 2);
        Assert.All(game.Flames.Where(flame => flame.Age > 0.1f), flame => Assert.True(Vector2.Distance(flame.Position, game.Position) > Minigame.StampRadius - 10f));
    }

    [Fact]
    public void Every_maze_has_a_way_out_even_after_the_walls_change()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var game = new MazeGame(seed % 2, new EventBus(), seed);
            while (game.Outcome == MinigameOutcome.Playing)
            {
                var (column, row) = MazeGame.CellAt(game.Position);
                var next = StepToExit(game, column, row);
                game.Update(Step, Toward(game, MazeGame.CellCenter(next.Column, next.Row)));
            }

            Assert.Equal(MinigameOutcome.Won, game.Outcome);
        }
    }

    [Fact]
    public void Walls_cannot_be_crossed()
    {
        var game = new MazeGame(0, new EventBus(), 8);
        var random = new Random(8);
        var direction = Vector2.UnitX;
        var cell = MazeGame.CellAt(game.Position);
        for (var i = 0; i < 60 * 40 && game.Outcome == MinigameOutcome.Playing; i++)
        {
            if (i % 20 == 0)
            {
                direction = new Vector2((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f);
            }

            var found = game.Found;
            var open = Enum.GetValues<Side>().Where(side => game.IsOpen(cell.Column, cell.Row, side)).Select(side => side.ToVector()).ToArray();
            game.Update(Step, new MinigameCommand(direction));
            var now = MazeGame.CellAt(game.Position);
            if (now != cell && game.Found == found)
            {
                Assert.Contains(new Vector2(now.Column - cell.Column, now.Row - cell.Row), open);
            }

            cell = now;
        }
    }

    [Fact]
    public void Words_hurt_three_times_and_the_stamp_clears_the_ones_nearby()
    {
        var game = new MeetingGame(0, new EventBus(), 2);
        WaitUntil(game, () => game.Words.Any(word => Vector2.Distance(word.Position, game.Position) < 100f));
        var before = game.Words.Count;
        game.Update(Step, new MinigameCommand(Vector2.Zero, true));
        Assert.True(game.Words.Count < before);

        WaitUntil(game, () => game.Outcome != MinigameOutcome.Playing);
        Assert.Equal(Minigame.MaxMistakes, game.Mistakes);
    }

    private static (int Column, int Row) StepToExit(MazeGame game, int column, int row)
    {
        var next = new Dictionary<(int, int), (int Column, int Row)> { [(game.ExitColumn, game.ExitRow)] = (game.ExitColumn, game.ExitRow) };
        var queue = new Queue<(int Column, int Row)>();
        queue.Enqueue((game.ExitColumn, game.ExitRow));
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            foreach (var side in Enum.GetValues<Side>())
            {
                var step = side.ToVector();
                var other = (cell.Column + (int)step.X, cell.Row + (int)step.Y);
                if (game.IsOpen(cell.Column, cell.Row, side) && next.TryAdd(other, cell))
                {
                    queue.Enqueue(other);
                }
            }
        }

        return next[(column, row)];
    }

    [Fact]
    public void What_is_lit_does_not_move()
    {
        var game = new BlackoutGame(0, new EventBus(), 7);
        WaitUntil(game, () => game.Lurkers.Count > 0);
        var lurker = game.Lurkers[0];
        var toward = Vector2.Normalize(lurker.Position - game.Position) * 0.02f;
        for (var i = 0; i < 120 && !lurker.IsLit; i++)
        {
            game.Update(Step, new MinigameCommand(toward));
        }

        Assert.True(lurker.IsLit);
        var before = lurker.Position;
        game.Update(Step, new MinigameCommand(toward));
        Assert.Equal(before, lurker.Position);
    }

    [Fact]
    public void The_phone_with_teeth_costs_time_and_the_other_one_counts()
    {
        var game = new PhoneGame(1, new EventBus(), 3);
        while (game.Outcome == MinigameOutcome.Playing)
        {
            var biter = game.Phones.FirstOrDefault(phone => phone.IsRinging && phone.HasTeeth);
            if (game.Answered == 1 && biter is not null)
            {
                var before = game.TimeLeft;
                for (var i = 0; i < 400 && biter.IsRinging; i++)
                {
                    game.Update(Step, Toward(game, biter.Position, game.Target == biter));
                }

                Assert.True(before - game.TimeLeft > PhoneGame.Penalty);
                Assert.Equal(1, game.Answered);
            }

            var good = game.Phones.FirstOrDefault(phone => phone.IsRinging && !phone.HasTeeth);
            game.Update(Step, good is null ? default : Toward(game, good.Position, game.Target == good));
        }

        Assert.Equal(MinigameOutcome.Won, game.Outcome);
    }

    [Fact]
    public void A_charging_chair_does_not_turn()
    {
        var game = new ChairsGame(0, new EventBus(), 2);
        WaitUntil(game, () => game.Chairs.Any(chair => chair.Mood == ChairMood.Charging));
        var chair = game.Chairs.First(chair => chair.Mood == ChairMood.Charging);
        var direction = chair.Direction;
        for (var i = 0; i < 20 && chair.Mood == ChairMood.Charging; i++)
        {
            Assert.Equal(direction, chair.Direction);
            game.Update(Step, new MinigameCommand(new Vector2(0f, 1f)));
        }
    }

    [Fact]
    public void Stamping_a_person_is_a_mistake()
    {
        var game = new ElevatorGame(0, new EventBus(), 4);
        for (var i = 0; i < 60 * 40 && game.Mistakes == 0 && game.Outcome == MinigameOutcome.Playing; i++)
        {
            var person = game.Passengers.FirstOrDefault(passenger => !passenger.IsStamped);
            game.Update(Step, person is null ? default : Toward(game, person.Position, game.Target is not null));
        }

        Assert.Equal(1, game.Mistakes);
    }

    [Fact]
    public void The_demon_only_sees_what_moves()
    {
        var game = new DemonGame(1, new EventBus(), 5);
        while (game.Outcome == MinigameOutcome.Playing)
        {
            var target = game.HasMug ? new Vector2(60f, game.Position.Y) : DemonGame.Mug;
            game.Update(Step, game.Gaze == DemonGaze.Away ? Toward(game, target) : default);
        }

        Assert.Equal(MinigameOutcome.Won, game.Outcome);
        Assert.Equal(0, game.Mistakes);

        var restless = new DemonGame(0, new EventBus(), 5);
        while (restless.Outcome == MinigameOutcome.Playing)
        {
            restless.Update(Step, new MinigameCommand(new Vector2(0f, restless.TimeLeft % 1f > 0.5f ? 1f : -1f)));
        }

        Assert.Equal(Minigame.MaxMistakes, restless.Mistakes);
    }

    [Fact]
    public void Enough_hits_on_the_real_copier_win()
    {
        var game = new CopierGame(1, new EventBus(), 6);
        while (game.Outcome == MinigameOutcome.Playing)
        {
            var real = game.Copiers.Single(copier => copier.IsReal);
            game.Update(Step, game.Phase == CopierPhase.Hunting ? Toward(game, real.Position, game.Target == real) : default);
        }

        Assert.Equal(MinigameOutcome.Won, game.Outcome);
        Assert.Equal(CopierGame.Goal, game.Hits);
    }

    [Fact]
    public void Doing_nothing_loses_the_mug_only_when_it_leaves_the_room()
    {
        var events = new EventBus();
        var takenAt = -1f;
        var game = new InvasionGame(0, events, 3);
        events.Subscribe<MinigameHappened>(happened => takenAt = happened.Moment == MinigameMoment.MugTaken && takenAt < 0f ? game.TimeLeft : takenAt);

        WaitUntil(game, () => game.Outcome != MinigameOutcome.Playing);

        Assert.Equal(MinigameOutcome.Lost, game.Outcome);
        Assert.True(takenAt - game.TimeLeft > 1f, "There must be time to put it right.");
    }

    [Fact]
    public void A_stamp_frees_the_mug()
    {
        var game = new InvasionGame(0, new EventBus(), 3);
        WaitUntil(game, () => game.Invaders.Any(invader => invader.HasMug));
        var thief = game.Invaders.First(invader => invader.HasMug);
        for (var i = 0; i < 600 && thief.HasMug && game.Outcome == MinigameOutcome.Playing; i++)
        {
            game.Update(Step, Toward(game, thief.Position, Vector2.Distance(game.Position, thief.Position) < 60f));
        }

        Assert.False(thief.HasMug);
        Assert.Equal(MinigameOutcome.Playing, game.Outcome);
    }

    [Fact]
    public void A_missed_stamp_takes_longer_to_recover_than_a_hit()
    {
        var events = new EventBus();
        var misses = 0;
        events.Subscribe<MinigameHappened>(happened => misses += happened.Moment == MinigameMoment.StampMissed ? 1 : 0);
        var game = new ImpostorGame(0, events, 1);
        for (var i = 0; i < 600 && game.Target is not null; i++)
        {
            game.Update(Step, new MinigameCommand(new Vector2(1f, 0.6f)));
        }

        for (var i = 0; i < 60; i++)
        {
            game.Update(Step, new MinigameCommand(Vector2.Zero, true));
        }

        Assert.Equal(2, misses);
    }

    [Fact]
    public void The_dark_wakes_up_when_the_object_is_picked_up()
    {
        var game = new HallwayGame(0, new EventBus(), 5);
        Assert.False(game.IsDarkAwake);

        Walk(game, () => game.IsDarkAwake);
        Assert.Empty(game.Objects);

        // Standing still is not an option.
        WaitUntil(game, () => game.Outcome != MinigameOutcome.Playing);
        Assert.Equal(MinigameOutcome.Lost, game.Outcome);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Every_hallway_can_be_escaped(int level)
    {
        var won = 0;
        for (var seed = 0; seed < 20; seed++)
        {
            var game = new HallwayGame(level, new EventBus(), seed);
            Walk(game, () => game.Outcome != MinigameOutcome.Playing);
            won += game.Outcome == MinigameOutcome.Won ? 1 : 0;
        }

        Assert.True(won >= 17, $"Escaped only {won} of 20.");
    }

    [Fact]
    public void The_impostor_does_not_move_while_the_manager_is_close()
    {
        var game = new ImpostorGame(1, new EventBus(), 4);
        var beside = game.Impostor.Position + new Vector2(100f, 0f);
        for (var i = 0; i < 300; i++)
        {
            game.Update(Step, Toward(game, beside));
        }

        for (var i = 0; i < 300; i++)
        {
            game.Update(Step, default);
            Assert.Equal(Tell.None, game.CurrentTell);
        }
    }

    [Fact]
    public void Three_impostors_win_and_an_innocent_costs_time()
    {
        var game = new ImpostorGame(0, new EventBus(), 2);
        var innocent = game.Suspects.First(suspect => suspect != game.Impostor);
        StampOn(game, innocent);
        Assert.True(innocent.IsCleared);
        Assert.True(game.TimeLeft < game.TotalSeconds - ImpostorGame.Penalty);

        while (game.Outcome == MinigameOutcome.Playing)
        {
            if (game.RevealLeft > 0f)
            {
                game.Update(Step, default);
            }
            else
            {
                StampOn(game, game.Impostor);
            }
        }

        Assert.Equal(MinigameOutcome.Won, game.Outcome);
        Assert.Equal(ImpostorGame.Goal, game.Found);
    }

    private static void StampOn(ImpostorGame game, Suspect suspect)
    {
        var found = game.Found;
        for (var i = 0; i < 900 && !suspect.IsCleared && game.Found == found; i++)
        {
            game.Update(Step, Toward(game, suspect.Position, game.Target == suspect));
        }
    }

    /// <summary>A sober walk down the hallway and back, through the gaps.</summary>
    private static void Walk(HallwayGame game, Func<bool> isDone)
    {
        for (var i = 0; i < 60 * 45 && !isDone(); i++)
        {
            var isBack = game.Objects.Count == 0;
            var side = isBack ? -1f : 1f;
            var x = game.Position.X;
            var wall = game.Walls
                .Where(candidate => isBack ? candidate.X < x + 16f : candidate.X + HallwayGame.WallWidth > x - 16f)
                .MinBy(candidate => MathF.Abs(candidate.X - x));
            var direction = new Vector2(side, 0f);
            if (wall is not null)
            {
                var up = wall.Gap - game.Position.Y;
                direction.Y = Math.Clamp(up / 12f, -1f, 1f);
            }
            else if (!isBack)
            {
                direction = Vector2.Normalize(game.Objects[0] - game.Position);
            }

            var stamp = game.Moths.Any(moth => !moth.IsStamped && Vector2.Distance(moth.Position, game.Position) < 80f);
            game.Update(Step, new MinigameCommand(direction, stamp));
        }
    }
}

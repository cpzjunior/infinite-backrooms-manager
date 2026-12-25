using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;
using Xunit;

namespace InfiniteBackroomsManager.Tests;

public class WorkShiftTests
{
    [Fact]
    public void Pick_up_catalog_and_store()
    {
        var driver = new ShiftDriver();
        var item = driver.Give(Category.Damp);

        driver.Catalog(Category.Damp);
        driver.WalkTo(StoreroomPlan.ShelfOf(Category.Damp));
        driver.Use();

        Assert.Empty(driver.Shift.Held);
        Assert.Equal(item, Assert.Single(driver.Shift.Inventory.ShelfOf(Category.Damp)!.Items));
        Assert.Equal(1, driver.Shift.Inventory.Audit(driver.Shift.Held).Correct);
    }

    [Fact]
    public void Two_hands_carry_two_objects()
    {
        var driver = new ShiftDriver();
        driver.Give(Category.Damp);
        driver.Give(Category.Damp);
        driver.Give(Category.Damp);

        Assert.Equal(WorkShift.Hands, driver.Shift.Held.Count);
        Assert.Equal(new[] { DenialReason.HandsFull }, driver.Denials);
    }

    [Fact]
    public void A_shelf_rejects_objects_without_the_right_label()
    {
        var driver = new ShiftDriver();
        driver.Give(Category.Damp);
        driver.WalkTo(StoreroomPlan.ShelfOf(Category.Damp));
        driver.Use();

        driver.Catalog(Category.Living);
        driver.WalkTo(StoreroomPlan.ShelfOf(Category.Damp));
        driver.Use();

        Assert.Equal(new[] { DenialReason.NeedsLabel, DenialReason.WrongShelf }, driver.Denials);
        Assert.Single(driver.Shift.Held);
    }

    [Fact]
    public void The_manager_stands_still_while_filling_in_the_form()
    {
        var driver = new ShiftDriver();
        driver.Give(Category.Damp);
        driver.WalkTo(StoreroomPlan.Desk);
        driver.Use();
        var position = driver.Shift.Position;
        var time = driver.Shift.TimeLeft;

        for (var i = 0; i < 30; i++)
        {
            driver.Send(new ManagerCommand(new Vector2(1f, 0f)));
        }

        Assert.NotNull(driver.Shift.OnForm);
        Assert.Equal(position, driver.Shift.Position);
        Assert.True(driver.Shift.TimeLeft < time);

        driver.Send(ManagerCommand.None with { CloseForm = true });
        Assert.Null(driver.Shift.OnForm);
        Assert.Null(driver.Shift.Held[0].Label);
    }

    [Fact]
    public void A_category_that_is_not_in_use_cannot_be_written()
    {
        var driver = new ShiftDriver();
        driver.Give(Category.Damp);

        driver.Catalog(Category.Paradoxical);

        Assert.Null(driver.Shift.Held[0].Label);
    }

    [Fact]
    public void A_matching_object_fills_an_order()
    {
        var driver = new ShiftDriver(OneOrder);
        driver.Shift.Inventory.Loose.Clear();
        driver.Give(Category.Damp);
        driver.Catalog(Category.Damp);
        driver.Wait(FirstOrder);
        Assert.Equal(Category.Damp, Assert.Single(driver.Shift.Orders.Open).Category);

        driver.WalkTo(StoreroomPlan.Counter);
        driver.Use();

        Assert.Equal(1, driver.Shift.Orders.Filled);
        Assert.Empty(driver.Shift.Held);
        Assert.Equal(0, driver.Shift.Inventory.RegisteredCount);
    }

    [Fact]
    public void A_wrong_label_comes_back_from_the_counter()
    {
        // The object is living, but the player writes "damp" on it, and somebody orders something damp.
        var driver = new ShiftDriver(OneOrder);
        driver.Shift.Inventory.Loose.Clear();
        var wrong = driver.Give(Category.Living);
        driver.Catalog(Category.Damp);
        driver.Shift.Orders.Update(60f, new[] { Category.Damp });

        driver.WalkTo(StoreroomPlan.Counter);
        driver.Use();

        Assert.Equal(0, driver.Shift.Orders.Filled);
        Assert.Null(wrong.Label);
        Assert.Contains(wrong, driver.Shift.Held);
        Assert.Equal(0, driver.Shift.Inventory.RegisteredCount);
    }

    [Fact]
    public void Tape_repairs_a_damaged_object_at_the_desk()
    {
        var driver = new ShiftDriver();
        var item = driver.Give(Category.Damp);
        driver.Catalog(Category.Damp);
        item.IsDamaged = true;

        driver.Use();

        Assert.False(item.IsDamaged);
        Assert.Equal(ShiftDriver.Quiet.Tape - 1, driver.Shift.TapeLeft);
    }

    [Fact]
    public void Leaving_through_a_door_enters_the_next_room_on_the_other_side()
    {
        var driver = new ShiftDriver();

        driver.Leave(Side.East);

        Assert.Equal(new RoomCoord(1, 0), driver.Shift.Room);
        Assert.InRange(driver.Shift.Position.X, 0f, 40f);

        driver.Leave(Side.West);
        Assert.True(driver.Shift.Room.IsHome);
    }

    [Fact]
    public void Tape_marks_the_floor_and_pins_the_room()
    {
        var driver = new ShiftDriver();
        driver.Leave(Side.North);

        driver.Send(ManagerCommand.None with { PlaceTape = true });

        var mark = Assert.Single(driver.Shift.Tape);
        Assert.Equal(Side.North, mark.Direction);
        Assert.True(driver.Shift.Corridors.IsPinned(driver.Shift.Room));
    }

    [Fact]
    public void Without_tape_there_is_an_explanation()
    {
        var driver = new ShiftDriver(ShiftDriver.Quiet with { Tape = 0 });

        driver.Send(ManagerCommand.None with { PlaceTape = true });

        Assert.Equal(new[] { DenialReason.NoTape }, driver.Denials);
    }

    [Fact]
    public void Diagonals_are_not_faster()
    {
        var driver = new ShiftDriver();
        var start = driver.Shift.Position;

        driver.Send(new ManagerCommand(new Vector2(1f, 1f)));

        Assert.Equal(ShiftDriver.Quiet.PlayerSpeed / 60f, Vector2.Distance(start, driver.Shift.Position), 2);
    }

    [Fact]
    public void Too_many_complaints_end_the_shift()
    {
        var rules = ShiftDriver.Quiet with { StartingStock = 3, FirstOrderSeconds = 0f, OrderIntervalSeconds = 0.1f, OrderSeconds = 1f };
        var driver = new ShiftDriver(rules);

        driver.Wait(5f);

        Assert.Equal(EndCause.Fired, driver.Result!.Value.Cause);
        Assert.Equal(0, driver.Result.Value.Stars);
    }

    [Fact]
    public void The_clock_ends_the_shift()
    {
        var ticks = new List<int>();
        var driver = new ShiftDriver(ShiftDriver.Quiet with { DurationSeconds = 12f, OrdersRequired = 0, StockTarget = 0 });
        driver.Events.Subscribe<ClosingTimeTicked>(tick => ticks.Add(tick.SecondsLeft));

        driver.Wait(12.5f);

        Assert.Equal(Enumerable.Range(1, 10).Reverse(), ticks);
        Assert.Equal(3, driver.Result!.Value.Stars);
    }

    [Fact]
    public void Objects_never_end_up_inside_a_wall_after_a_shift()
    {
        var rules = ShiftDriver.Quiet with { ItemIntervalSeconds = 0.2f, MaxLoose = 25, ItemRange = 3, HallShiftIntervalSeconds = 1f };
        var driver = new ShiftDriver(rules);

        for (var i = 0; i < 10; i++)
        {
            driver.Wait(1f);
            Assert.All(driver.Shift.Inventory.Loose, loose =>
                Assert.False(driver.Shift.Corridors.RoomAt(loose.Room).IsSolid(RoomMap.CellAt(loose.Position))));
        }
    }

    [Fact]
    public void Copies_appear_without_a_label()
    {
        var driver = new ShiftDriver(ShiftDriver.Quiet with { StartingStock = 3, DuplicateIntervalSeconds = 1f });

        driver.Wait(1.1f);

        Assert.Equal(1, driver.Shift.Inventory.Audit(driver.Shift.Held).Unregistered);
    }

    [Fact]
    public void Lights_go_out_and_come_back()
    {
        var changes = new List<bool>();
        var driver = new ShiftDriver(ShiftDriver.Quiet with { BlackoutIntervalSeconds = 5f, BlackoutSeconds = 2f });
        driver.Events.Subscribe<BlackoutChanged>(change => changes.Add(change.IsDark));

        driver.Wait(8f);

        Assert.Equal(new[] { true, false }, changes);
    }

    private const float FirstOrder = 6f;

    /// <summary>A single order, for whatever exists after a few seconds.</summary>
    private static readonly ShiftRules OneOrder = ShiftDriver.Quiet with { FirstOrderSeconds = FirstOrder, OrderIntervalSeconds = 9999f };
}

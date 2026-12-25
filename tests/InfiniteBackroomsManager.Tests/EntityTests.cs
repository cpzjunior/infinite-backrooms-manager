using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;
using Xunit;

namespace InfiniteBackroomsManager.Tests;

public class EntityTests
{
    private static readonly ShiftRules Stocked = ShiftDriver.Quiet with { StartingStock = 6 };

    private static int OnShelves(ShiftDriver driver) => driver.Shift.Inventory.Shelves.Sum(shelf => shelf.Items.Count);

    [Fact]
    public void The_borrower_hides_an_object_a_room_or_two_away()
    {
        var driver = new ShiftDriver(Stocked);
        var looseBefore = driver.Shift.Inventory.Loose.ToArray();

        // The manager is far away and does not interfere.
        driver.Leave(Side.South);
        driver.Shift.Crew.Send(EntityKind.Borrower, Side.North);
        driver.Wait(60f);

        var stolen = Assert.Single(driver.Shift.Inventory.Loose.Except(looseBefore));
        Assert.Equal(5, OnShelves(driver));
        Assert.InRange(stolen.Room.DistanceFromHome, 1, 2);
        Assert.Empty(driver.Shift.Crew.Entities);
        Assert.Equal(1, driver.Shift.Inventory.Audit(driver.Shift.Held).Missing);
    }

    [Fact]
    public void The_borrower_leaves_a_trail()
    {
        var driver = new ShiftDriver(Stocked);
        driver.Leave(Side.South);
        driver.Shift.Crew.Send(EntityKind.Borrower, Side.North);
        driver.Wait(15f);

        Assert.Contains(driver.Shift.Crew.Crumbs, crumb => crumb.Room.IsHome);
    }

    [Fact]
    public void The_rearranger_moves_two_objects()
    {
        var driver = new ShiftDriver(Stocked);
        var moves = 0;
        driver.Events.Subscribe<ItemMisplaced>(_ => moves++);
        driver.Leave(Side.South);
        driver.Shift.Crew.Send(EntityKind.Rearranger, Side.North);
        driver.Wait(60f);

        Assert.Equal(6, OnShelves(driver));

        Assert.Equal(2, moves);
        Assert.Empty(driver.Shift.Crew.Entities);
    }

    [Fact]
    public void The_gnawer_damages_three_objects()
    {
        var driver = new ShiftDriver(Stocked);
        driver.Leave(Side.South);
        driver.Shift.Crew.Send(EntityKind.Gnawer, Side.North);
        driver.Wait(60f);

        Assert.Equal(3, driver.Shift.Inventory.Audit(driver.Shift.Held).Damaged);
    }

    [Fact]
    public void A_stamp_stops_an_entity_and_recovers_the_object()
    {
        var driver = new ShiftDriver(Stocked);
        var stopped = 0;
        driver.Events.Subscribe<EntityStopped>(_ => stopped++);
        var thief = driver.Shift.Crew.Send(EntityKind.Borrower, Side.North);
        while (thief.Carried is null)
        {
            driver.Send(ManagerCommand.None);
        }

        Assert.Equal(1, driver.Shift.Crew.Stamp(RoomCoord.Home, thief.Position + new Vector2(50f, 0f)));

        Assert.Equal(EntityState.Stunned, thief.State);
        Assert.Null(thief.Carried);
        Assert.Equal(1, stopped);
        Assert.Contains(driver.Shift.Inventory.Loose, loose => loose.Room.IsHome);
    }

    [Fact]
    public void A_stamp_only_reaches_the_same_room_and_radius()
    {
        var driver = new ShiftDriver(Stocked);
        var thief = driver.Shift.Crew.Send(EntityKind.Borrower, Side.North);

        Assert.Equal(0, driver.Shift.Crew.Stamp(new RoomCoord(1, 0), thief.Position));
        Assert.Equal(0, driver.Shift.Crew.Stamp(RoomCoord.Home, thief.Position + new Vector2(Stocked.StampRadius + 1f, 0f)));
    }

    [Fact]
    public void The_stamp_needs_time_between_two_uses()
    {
        var driver = new ShiftDriver(Stocked);
        var stamps = 0;
        driver.Events.Subscribe<StampUsed>(_ => stamps++);

        for (var i = 0; i < 60; i++)
        {
            driver.Send(ManagerCommand.None with { Stamp = true });
        }

        Assert.Equal(1, stamps);
    }

    [Fact]
    public void Touching_a_thief_with_loot_is_enough()
    {
        var driver = new ShiftDriver(Stocked);
        var thief = driver.Shift.Crew.Send(EntityKind.Borrower, Side.North);
        driver.Shift.Crew.Touch(RoomCoord.Home, thief.Position, 30f);
        Assert.Equal(EntityState.Approaching, thief.State);

        while (thief.Carried is null)
        {
            driver.Send(ManagerCommand.None);
        }

        driver.Shift.Crew.Touch(RoomCoord.Home, thief.Position, 30f);

        Assert.Null(thief.Carried);
        Assert.Equal(EntityState.Leaving, thief.State);
    }

    [Fact]
    public void Everybody_is_slower_than_the_manager()
    {
        Assert.All(EntityCatalog.All, profile => Assert.True(profile.CarryingSpeed < ShiftRules.Default.PlayerSpeed * 0.8f));
    }
}

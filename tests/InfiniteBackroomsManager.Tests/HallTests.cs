using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Stock;
using Xunit;

namespace InfiniteBackroomsManager.Tests;

public class HallTests
{
    private static IEnumerable<RoomCoord> Rooms(int range) =>
        from x in Enumerable.Range(-range, range * 2 + 1)
        from y in Enumerable.Range(-range, range * 2 + 1)
        select new RoomCoord(x, y);

    [Fact]
    public void Neighbors_agree_about_the_door_between_them()
    {
        var corridors = new Corridors(7, 0.4f, 1f);
        corridors.Pin(new RoomCoord(1, 1));
        corridors.Shift(new[] { new RoomCoord(2, 0) });

        foreach (var room in Rooms(6))
        {
            foreach (var side in Sides.All)
            {
                Assert.Equal(corridors.RoomAt(room).IsOpen(side), corridors.RoomAt(room.Neighbor(side)).IsOpen(side.Opposite()));
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void The_way_home_always_leads_home(int seed)
    {
        // No shortcuts at all: the worst building possible.
        var corridors = new Corridors(seed, 0f, 1f);
        foreach (var start in Rooms(8).Where(room => !room.IsHome))
        {
            var room = start;
            var steps = 0;
            while (!room.IsHome)
            {
                var side = corridors.WayHome(room);
                Assert.True(corridors.RoomAt(room).IsOpen(side));
                room = room.Neighbor(side);
                steps++;
            }

            Assert.Equal(start.DistanceFromHome, steps);
        }
    }

    [Fact]
    public void A_room_is_the_same_every_time()
    {
        var room = new RoomCoord(-31, 47);
        var first = new Corridors(5, 0.4f, 0.5f).RoomAt(room);
        var second = new Corridors(5, 0.4f, 0.5f).RoomAt(room);

        Assert.Equal(first.FreeCells(), second.FreeCells());
        Assert.Equal(first.Sign, second.Sign);
        Assert.Equal(first.Landmark, second.Landmark);
    }

    [Fact]
    public void Every_floor_cell_can_be_reached_from_every_door()
    {
        var corridors = new Corridors(3, 0.5f, 1f);
        foreach (var coord in Rooms(3))
        {
            var room = corridors.RoomAt(coord);
            var center = new Cell(RoomMap.Columns / 2, RoomMap.Rows / 2);
            foreach (var cell in room.FreeCells().Where((cell, index) => index % 9 == 0 && cell != center))
            {
                Assert.NotNull(RoomPaths.NextStep(room, cell, center));
            }

            foreach (var side in Sides.All.Where(room.IsOpen))
            {
                Assert.NotNull(RoomPaths.NextStep(room, RoomMap.DoorCell(side), center));
            }
        }
    }

    [Fact]
    public void A_shift_changes_the_corridors_but_not_the_rooms_with_tape()
    {
        var corridors = new Corridors(11, 0.45f, 1f);
        var taped = new RoomCoord(1, 2);
        corridors.Pin(taped);
        var before = Rooms(3).ToDictionary(room => room, room => corridors.RoomAt(room).FreeCells().ToArray());
        var doors = Sides.All.Select(corridors.RoomAt(taped).IsOpen).ToArray();

        for (var i = 0; i < 4; i++)
        {
            corridors.Shift(new[] { RoomCoord.Home });
        }

        Assert.Equal(before[taped], corridors.RoomAt(taped).FreeCells());
        Assert.Equal(doors, Sides.All.Select(corridors.RoomAt(taped).IsOpen));
        Assert.Equal(before[RoomCoord.Home], corridors.RoomAt(RoomCoord.Home).FreeCells());
        Assert.True(before.Count(pair => !pair.Value.SequenceEqual(corridors.RoomAt(pair.Key).FreeCells())) > 25);
    }

    [Fact]
    public void Honest_signs_point_home_and_lying_ones_at_a_real_door()
    {
        var honest = new Corridors(9, 0.4f, 1f);
        var liars = new Corridors(9, 0.4f, 0f);
        foreach (var room in Rooms(5).Where(room => !room.IsHome))
        {
            Assert.Equal(honest.WayHome(room), honest.RoomAt(room).Sign);
            Assert.True(liars.RoomAt(room).IsOpen(liars.RoomAt(room).Sign!.Value));
        }

        Assert.Contains(Rooms(5).Where(room => !room.IsHome), room => liars.RoomAt(room).Sign != liars.WayHome(room));
    }

    [Fact]
    public void Walking_diagonally_into_a_wall_slides_along_it()
    {
        var room = RoomGenerator.BuildStoreroom();
        var start = new Vector2(100f, 40f + 13f);

        var end = room.Move(start, new Vector2(5f, -5f), 13f);

        Assert.Equal(new Vector2(105f, 53f), end);
    }

    [Fact]
    public void Every_category_has_a_shelf_with_a_free_cell_in_front()
    {
        var room = RoomGenerator.BuildStoreroom();

        Assert.Equal(7, StoreroomPlan.Stations.Count);
        foreach (var category in System.Enum.GetValues<Category>())
        {
            Assert.Equal(StationKind.Shelf, StoreroomPlan.ShelfOf(category).Kind);
        }

        Assert.All(StoreroomPlan.Stations, station => Assert.False(room.IsSolid(station.Front)));
    }
}

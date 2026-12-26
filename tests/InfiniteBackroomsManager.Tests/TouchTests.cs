using System;
using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Input;
using InfiniteBackroomsManager.Rendering;
using Microsoft.Xna.Framework;
using Xunit;
using NVector2 = System.Numerics.Vector2;

namespace InfiniteBackroomsManager.Tests;

public class TouchStickTests
{
    private static readonly Vector2 Start = new(300f, 400f);

    private readonly TouchStick _stick = new(TouchLayout.IsOnStickSide);

    private Vector2 Read(Vector2 position, bool started = false, int id = 1) =>
        _stick.Read(new[] { new TouchPoint(id, started, position) });

    [Fact]
    public void It_is_born_under_the_finger_and_a_trembling_finger_does_not_walk()
    {
        Assert.Equal(Vector2.Zero, Read(Start, started: true));
        Assert.Equal(Start, _stick.Center);
        Assert.Equal(Vector2.Zero, Read(Start + new Vector2(10f, -8f)));
    }

    [Fact]
    public void Turning_back_answers_at_once_however_far_the_finger_went()
    {
        Read(Start, started: true);
        Read(Start + new Vector2(250f, 0f));

        var back = Read(Start + new Vector2(250f - TouchStick.Radius - TouchStick.DeadZone - 1f, 0f));

        Assert.True(back.X < 0f);
    }

    [Fact]
    public void The_right_thumb_never_takes_it_and_it_ends_with_its_finger()
    {
        Read(TouchLayout.Stamp, started: true, id: 2);
        Assert.False(_stick.IsHeld);

        Read(Start, started: true);
        _stick.Read(new[] { new TouchPoint(2, true, TouchLayout.Stamp), new TouchPoint(1, false, Start + new Vector2(0f, 60f)) });
        Assert.True(_stick.IsHeld);

        Assert.Equal(Vector2.Zero, _stick.Read(Array.Empty<TouchPoint>()));
        Assert.False(_stick.IsHeld);
    }
}

public class TouchManagerTests
{
    private static readonly Vector2 Start = new(300f, 400f);

    private readonly TouchManager _manager = new();

    [Theory]
    [InlineData(20f, 0f)]
    [InlineData(-14f, 50f)]
    [InlineData(200f, -330f)]
    public void Any_push_walks_at_full_speed_in_its_exact_direction(float x, float y)
    {
        _manager.Read(new[] { new TouchPoint(1, true, Start) });
        var command = _manager.Read(new[] { new TouchPoint(1, false, Start + new Vector2(x, y)) });

        Assert.Equal(1f, command.Direction.Length(), 3);
        Assert.True(NVector2.Dot(command.Direction, NVector2.Normalize(new NVector2(x, y))) > 0.9999f);
        Assert.False(command.Stamp);
    }

    [Fact]
    public void Letting_go_stops_at_once()
    {
        _manager.Read(new[] { new TouchPoint(1, true, Start) });
        _manager.Read(new[] { new TouchPoint(1, false, Start + new Vector2(60f, 0f)) });

        Assert.Equal(default, _manager.Read(Array.Empty<TouchPoint>()));
    }

    [Theory]
    [InlineData(700f, 300f, true)]
    [InlineData(1196f, 632f, true)]
    [InlineData(1390f, 500f, true)]
    [InlineData(600f, 300f, false)]
    [InlineData(-90f, 500f, false)]
    [InlineData(1240f, 34f, false)]
    [InlineData(1240f, 88f, true)]
    [InlineData(1000f, 40f, false)]
    public void The_right_side_stamps_except_for_the_bar(float x, float y, bool expected) =>
        Assert.Equal(expected, _manager.Read(new[] { new TouchPoint(1, true, new Vector2(x, y)) }).Stamp);

    [Fact]
    public void A_tap_stamps_once_while_the_other_thumb_walks()
    {
        _manager.Read(new[] { new TouchPoint(1, true, Start) });
        var walk = new TouchPoint(1, false, Start + new Vector2(0f, 60f));

        var tap = _manager.Read(new[] { walk, new TouchPoint(2, true, TouchLayout.Stamp) });
        var held = _manager.Read(new[] { walk, new TouchPoint(2, false, TouchLayout.Stamp) });

        Assert.True(tap.Stamp);
        Assert.False(held.Stamp);
        Assert.Equal(tap.Direction, held.Direction);
        Assert.Equal(1f, tap.Direction.Y, 3);
    }
}

public class TouchMenuButtonTests
{
    [Theory]
    [InlineData(0f, -60f, MenuButton.Up)]
    [InlineData(20f, 60f, MenuButton.Down)]
    [InlineData(-90f, 10f, MenuButton.Left)]
    [InlineData(40f, -30f, MenuButton.Right)]
    public void The_side_of_the_pad_gives_the_direction(float x, float y, MenuButton expected) =>
        Assert.Equal(expected, TouchLayout.MenuButtonAt(TouchLayout.MenuPad + new Vector2(x, y)));

    [Fact]
    public void The_middle_of_the_pad_and_the_rows_are_not_buttons()
    {
        Assert.Null(TouchLayout.MenuButtonAt(TouchLayout.MenuPad));
        for (var y = 0f; y < 720f; y += 4f)
        {
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(TouchLayout.RowsStart, y)));
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(TouchLayout.RowsStart + TouchLayout.MenuRoom, y)));
        }
    }

    [Fact]
    public void A_button_counts_once_per_press()
    {
        Assert.Equal(MenuButton.Confirm, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuConfirm) }));
        Assert.Equal(MenuButton.Back, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuBack) }));
        Assert.Null(TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, false, TouchLayout.MenuConfirm) }));
    }

    [Fact]
    public void Lowered_buttons_are_pressed_where_they_are_drawn()
    {
        var lowered = new[] { new TouchPoint(1, true, TouchLayout.MenuPad + new Vector2(0f, 60f + TouchLayout.LowMenuShift)) };

        Assert.Equal(MenuButton.Down, TouchLayout.PressedMenuButton(lowered, TouchLayout.LowMenuShift));
        Assert.True(TouchLayout.MenuPad.Y + TouchLayout.LowMenuShift + TouchLayout.MenuPadRadius <= 720f);
        Assert.True(TouchLayout.MenuConfirm.Y + TouchLayout.LowMenuShift + TouchLayout.MenuConfirmRadius <= 720f);
    }
}

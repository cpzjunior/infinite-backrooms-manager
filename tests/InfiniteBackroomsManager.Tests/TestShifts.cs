using System;
using System.Collections.Generic;
using System.Numerics;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Tests;

/// <summary>Drives a shift by hand, step by step, for the tests.</summary>
internal sealed class ShiftDriver
{
    private const float Step = 1f / 60f;

    /// <summary>A quiet shift: nothing happens unless the test makes it happen.</summary>
    public static readonly ShiftRules Quiet = ShiftRules.Default with
    {
        DurationSeconds = 600f,
        FirstOrderSeconds = 9999f,
        StartingStock = 0,
        ItemIntervalSeconds = 9999f,
    };

    public ShiftDriver(ShiftRules? rules = null, int seed = 1)
    {
        Events.Subscribe<ActionDenied>(denied => Denials.Add(denied.Reason));
        Events.Subscribe<ShiftEnded>(ended => Result = ended.Result);
        Shift = new WorkShift(rules ?? Quiet, Events, seed);
        Wait(3.1f);
    }

    public EventBus Events { get; } = new();

    public WorkShift Shift { get; }

    public List<DenialReason> Denials { get; } = new();

    public ShiftResult? Result { get; private set; }

    public void Send(ManagerCommand command) => Shift.Update(Step, command);

    public void Use() => Send(ManagerCommand.None with { Use = true });

    public void Wait(float seconds)
    {
        for (var time = 0f; time < seconds; time += Step)
        {
            Send(ManagerCommand.None);
        }
    }

    /// <summary>Walks to a point of the current room by the shortest path.</summary>
    public void WalkTo(Vector2 target)
    {
        for (var i = 0; i < 3000 && Vector2.Distance(Shift.Position, target) > 4f; i++)
        {
            var next = RoomPaths.NextStep(Shift.Map, RoomMap.CellAt(Shift.Position), RoomMap.CellAt(target));
            var delta = (next is { } cell ? RoomMap.CenterOf(cell) : target) - Shift.Position;
            Send(new ManagerCommand(delta / MathF.Max(1f, delta.Length())));
        }
    }

    public void WalkTo(Station station) => WalkTo(RoomMap.CenterOf(station.Front));

    /// <summary>Leaves the room through a door.</summary>
    public void Leave(Side side)
    {
        WalkTo(RoomMap.CenterOf(RoomMap.DoorCell(side)));
        var room = Shift.Room;
        for (var i = 0; i < 60 && Shift.Room == room; i++)
        {
            Send(new ManagerCommand(side.ToVector()));
        }
    }

    /// <summary>Puts an object at the feet of the manager and picks it up.</summary>
    public StockItem Give(Category category, Symptoms? symptoms = null)
    {
        var item = new StockItem(1000 + Shift.Held.Count, ObjectKind.Mug, symptoms ?? Manual.SymptomOf(category), category);
        Shift.Inventory.Loose.Add(new LooseItem(item, Shift.Room, Shift.Position));
        Use();
        return item;
    }

    /// <summary>Catalogs the object in hand at the desk.</summary>
    public void Catalog(Category label)
    {
        WalkTo(StoreroomPlan.Desk);
        Use();
        Send(ManagerCommand.None with { Label = label });
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Core.Simulation;

/// <summary>How well a bot plays.</summary>
/// <param name="Name">Name for the reports.</param>
/// <param name="ThinkSeconds">Pause after every use of a button, and time to read the form (doubled).</param>
/// <param name="MislabelChance">0 to 1: how often it writes the wrong category on an object with two symptoms.</param>
/// <param name="WrongDoorChance">0 to 1: how often it takes a wrong door on entering a room.</param>
/// <param name="NoticeChance">0 to 1: how often it reacts to an entity it could see.</param>
public sealed record BotProfile(string Name, float ThinkSeconds, float MislabelChance, float WrongDoorChance, float NoticeChance)
{
    /// <summary>Somebody on the first day of any job.</summary>
    public static readonly BotProfile Weak = new("Weak", 1.5f, 0.4f, 0.35f, 0.35f);

    /// <summary>A normal player.</summary>
    public static readonly BotProfile Medium = new("Medium", 0.7f, 0.15f, 0.12f, 0.75f);

    /// <summary>A ceiling: hardly any human plays like this.</summary>
    public static readonly BotProfile Strong = new("Strong", 0.3f, 0.02f, 0.02f, 1f);
}

/// <summary>
/// Plays a shift through the same commands as a person. It exists to measure the difficulty, so
/// its mistakes matter more than its talent: it hesitates, misreads and takes wrong doors.
/// </summary>
/// <remarks>It knows where the objects are, which people only learn from the announcements.</remarks>
public sealed class ManagerBot : IManagerController
{
    private readonly BotProfile _profile;
    private readonly Random _random;
    private readonly Dictionary<Entity, bool> _noticed = new();
    private RoomCoord _lastRoom = RoomCoord.Home;
    private Side? _wrongDoor;
    private float _thinking;

    /// <summary>Hires a bot.</summary>
    /// <param name="profile">How well it plays.</param>
    /// <param name="seed">Seed of its mistakes.</param>
    public ManagerBot(BotProfile profile, int seed)
    {
        _profile = profile;
        _random = new Random(seed);
    }

    /// <inheritdoc />
    public ManagerCommand GetCommand(WorkShift shift, float deltaSeconds)
    {
        NoticeNewRoom(shift);
        _thinking -= deltaSeconds;
        if (_thinking > 0f)
        {
            return ManagerCommand.None;
        }

        if (shift.OnForm is { } item)
        {
            _thinking = _profile.ThinkSeconds;
            return ManagerCommand.None with { Label = Read(shift, item) };
        }

        if (Defend(shift) is { } defense)
        {
            return defense;
        }

        var (room, target, wanted) = Decide(shift);
        if (shift.Room != room)
        {
            return Go(shift, DoorToward(shift, room));
        }

        if (wanted != InteractionKind.None && shift.CurrentInteraction.Kind == wanted && Vector2.Distance(shift.Position, target) < 60f)
        {
            _thinking = _profile.ThinkSeconds * (wanted == InteractionKind.Catalog ? 2f : 1f);
            return ManagerCommand.None with { Use = true };
        }

        return new ManagerCommand(DirectionTo(shift, target));
    }

    /// <summary>The most useful thing to do: a room, a point in it and the expected interaction.</summary>
    private static (RoomCoord Room, Vector2 Target, InteractionKind Wanted) Decide(WorkShift shift)
    {
        var held = shift.Held;
        if (held.Any(item => shift.Orders.Matching(item) is not null))
        {
            return AtStation(StoreroomPlan.Counter, InteractionKind.Deliver);
        }

        if (held.Any(item => item.Label is null) && (held.Count == WorkShift.Hands || !AnyLooseNear(shift)))
        {
            return AtStation(StoreroomPlan.Desk, InteractionKind.Catalog);
        }

        if (held.Any(item => item.IsDamaged && item.Label is not null) && shift.TapeLeft > 0)
        {
            return AtStation(StoreroomPlan.Desk, InteractionKind.Repair);
        }

        if (held.Count < WorkShift.Hands && !held.Any(item => item.Label is null) && ShelfToVisit(shift) is { } shelf)
        {
            return AtStation(StoreroomPlan.ShelfOf(shelf.Category), InteractionKind.Take);
        }

        if (held.FirstOrDefault(item => item.Label is not null) is { } labeled)
        {
            return AtStation(StoreroomPlan.ShelfOf(labeled.Label!.Value), InteractionKind.Store);
        }

        // The closest object, unless there is no time left to bring it back.
        var loose = shift.Inventory.Loose
            .Where(candidate => candidate.Room.IsHome || shift.TimeLeft > 14f + candidate.Room.DistanceFromHome * 12f)
            .OrderBy(candidate => DistanceBetween(shift.Room, candidate.Room))

            // In other rooms the oldest one: distances that change with every step would make the
            // bot change its mind halfway and walk in circles.
            .ThenBy(candidate => candidate.Room == shift.Room ? Vector2.Distance(shift.Position, candidate.Position) : candidate.Item.Id)
            .FirstOrDefault();
        return loose is null
            ? (RoomCoord.Home, new Vector2(RoomMap.Width / 2f, RoomMap.Height / 2f), InteractionKind.None)
            : (loose.Room, loose.Position, InteractionKind.PickUp);
    }

    private static (RoomCoord, Vector2, InteractionKind) AtStation(Station station, InteractionKind wanted) =>
        (RoomCoord.Home, RoomMap.CenterOf(station.Front), wanted);

    /// <summary>A shelf with something to fix or with something that was ordered.</summary>
    private static Shelf? ShelfToVisit(WorkShift shift)
    {
        foreach (var shelf in shift.Inventory.Shelves)
        {
            if (shelf.NextToTake() is not { } next)
            {
                continue;
            }

            var needsFixing = next.Label != shelf.Category || (next.IsDamaged && shift.TapeLeft > 0);
            if (needsFixing || shift.Orders.Matching(next) is not null)
            {
                return shelf;
            }
        }

        return null;
    }

    private static bool AnyLooseNear(WorkShift shift) =>
        shift.TimeLeft > 30f && shift.Inventory.Loose.Any(loose => DistanceBetween(shift.Room, loose.Room) <= 1 && !loose.Room.IsHome) && !shift.Room.IsHome;

    private static int DistanceBetween(RoomCoord a, RoomCoord b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    private ManagerCommand? Defend(WorkShift shift)
    {
        foreach (var entity in shift.Crew.Entities)
        {
            if (entity.Room != shift.Room || entity.State == EntityState.Stunned || (entity.State == EntityState.Leaving && entity.Carried is null))
            {
                continue;
            }

            if (!_noticed.TryGetValue(entity, out var noticed))
            {
                noticed = _random.NextDouble() < _profile.NoticeChance;
                _noticed[entity] = noticed;
            }

            if (!noticed || shift.StampCooldown > 1f)
            {
                continue;
            }

            if (shift.StampCooldown <= 0f && Vector2.Distance(entity.Position, shift.Position) < shift.Rules.StampRadius * 0.9f)
            {
                return ManagerCommand.None with { Stamp = true };
            }

            return new ManagerCommand(DirectionTo(shift, entity.Position));
        }

        return null;
    }

    private Category Read(WorkShift shift, StockItem item)
    {
        var symptoms = Enum.GetValues<Symptoms>().Where(symptom => symptom != Symptoms.None && item.Symptoms.HasFlag(symptom)).ToArray();
        if (symptoms.Length < 2 || _random.NextDouble() >= _profile.MislabelChance)
        {
            return item.TrueCategory;
        }

        // The typical mistake: noticing the other symptom and forgetting the order of the manual.
        return shift.Manual.Priority.Last(category => category != Category.Ordinary && item.Symptoms.HasFlag(Manual.SymptomOf(category)));
    }

    private void NoticeNewRoom(WorkShift shift)
    {
        if (shift.Room == _lastRoom)
        {
            return;
        }

        _lastRoom = shift.Room;
        _wrongDoor = null;
        if (!shift.Room.IsHome && _random.NextDouble() < _profile.WrongDoorChance)
        {
            var open = Sides.All.Where(shift.Map.IsOpen).ToArray();
            _wrongDoor = open[_random.Next(open.Length)];
        }
    }

    /// <summary>First door of the shortest way to a room (breadth-first search over rooms).</summary>
    private Side DoorToward(WorkShift shift, RoomCoord goal)
    {
        if (_wrongDoor is { } wrong && shift.Map.IsOpen(wrong))
        {
            return wrong;
        }

        var first = new Dictionary<RoomCoord, Side>();
        var queue = new Queue<RoomCoord>();
        queue.Enqueue(shift.Room);
        while (queue.Count > 0)
        {
            var room = queue.Dequeue();
            foreach (var side in Sides.All)
            {
                var next = room.Neighbor(side);
                if (next == shift.Room || first.ContainsKey(next) || next.DistanceFromHome > 9 || !shift.Corridors.IsOpen(room, side))
                {
                    continue;
                }

                first[next] = room == shift.Room ? side : first[room];
                if (next == goal)
                {
                    return first[next];
                }

                queue.Enqueue(next);
            }
        }

        return shift.Room.IsHome ? Side.North : shift.Corridors.WayHome(shift.Room);
    }

    private static ManagerCommand Go(WorkShift shift, Side door)
    {
        var cell = RoomMap.DoorCell(door);

        // Once in the doorway, keep walking out of the screen.
        return RoomMap.CellAt(shift.Position) == cell
            ? new ManagerCommand(door.ToVector())
            : new ManagerCommand(DirectionTo(shift, RoomMap.CenterOf(cell)));
    }

    private static Vector2 DirectionTo(WorkShift shift, Vector2 target)
    {
        var here = RoomMap.CellAt(shift.Position);
        here = new Cell(Math.Clamp(here.Column, 0, RoomMap.Columns - 1), Math.Clamp(here.Row, 0, RoomMap.Rows - 1));
        var step = RoomPaths.NextStep(shift.Map, here, RoomMap.CellAt(target));
        var point = step is { } next ? RoomMap.CenterOf(next) : target;
        var delta = point - shift.Position;

        // Going around a corner means being centered in the corridor first.
        if (step is { } cell)
        {
            var center = RoomMap.CenterOf(here);
            if (cell.Column != here.Column && MathF.Abs(shift.Position.Y - center.Y) > 6f)
            {
                delta = new Vector2(0f, center.Y - shift.Position.Y);
            }
            else if (cell.Row != here.Row && MathF.Abs(shift.Position.X - center.X) > 6f)
            {
                delta = new Vector2(center.X - shift.Position.X, 0f);
            }
        }

        return delta.Length() < 3f ? Vector2.Zero : Vector2.Normalize(delta);
    }
}

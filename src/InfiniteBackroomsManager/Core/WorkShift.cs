using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Core;

/// <summary>Where a shift is.</summary>
public enum ShiftPhase
{
    /// <summary>3, 2, 1.</summary>
    Countdown,

    /// <summary>Working.</summary>
    Running,

    /// <summary>Finished.</summary>
    Over,
}

/// <summary>What the use button would do right now; the HUD shows it as a hint.</summary>
public enum InteractionKind
{
    /// <summary>Nothing within reach.</summary>
    None,

    /// <summary>Pick up an object from the floor.</summary>
    PickUp,

    /// <summary>Open the catalog form at the desk.</summary>
    Catalog,

    /// <summary>Tape a damaged object at the desk.</summary>
    Repair,

    /// <summary>Put an object on its shelf.</summary>
    Store,

    /// <summary>Take an object from a shelf.</summary>
    Take,

    /// <summary>Hand an object over at the counter.</summary>
    Deliver,

    /// <summary>There is something here, but it cannot be used now.</summary>
    Denied,
}

/// <summary>What the use button would do, and with what.</summary>
/// <param name="Kind">What it would do.</param>
/// <param name="Item">The object involved, if any.</param>
/// <param name="Shelf">The shelf involved, if any.</param>
/// <param name="Reason">Why it cannot be done, when <paramref name="Kind"/> is <see cref="InteractionKind.Denied"/>.</param>
public readonly record struct Interaction(InteractionKind Kind, StockItem? Item = null, Shelf? Shelf = null, DenialReason? Reason = null);

/// <summary>An arrow of tape on the floor.</summary>
/// <param name="Room">Which room.</param>
/// <param name="Position">Where.</param>
/// <param name="Direction">Where it points: where the manager was looking.</param>
public readonly record struct TapeMark(RoomCoord Room, Vector2 Position, Side Direction);

/// <summary>
/// The rules of one shift. It receives commands, publishes events and exposes its state to be
/// drawn; it does not know that a screen or a keyboard exists.
/// </summary>
public sealed class WorkShift
{
    /// <summary>Longest step accepted; a slow frame slows the game down instead of skipping walls.</summary>
    public const float MaxStepSeconds = 1f / 30f;

    /// <summary>Most objects the manager carries.</summary>
    public const int Hands = 2;

    /// <summary>Half of the side of the manager's body.</summary>
    public const float BodyHalfSize = 13f;

    private const float CountdownSeconds = 3f;
    private const float PickUpReach = 48f;
    private const float StationReach = 46f;
    private const float TouchReach = 34f;
    private const int ClosingTicks = 10;

    private readonly IEventBus _events;
    private readonly Random _random;
    private readonly ItemFactory _factory;
    private readonly List<StockItem> _held = new();
    private readonly List<TapeMark> _tape = new();
    private float _nextItem;
    private float _nextBlackout;
    private float _nextHallShift;
    private float _nextDuplicate;
    private int _lastTick;

    /// <summary>Opens the storeroom.</summary>
    /// <param name="rules">Rules of the shift.</param>
    /// <param name="events">Where everything that happens is announced.</param>
    /// <param name="seed">The same seed and the same commands give the same shift.</param>
    public WorkShift(ShiftRules rules, IEventBus events, int seed)
    {
        Rules = rules;
        _events = events;

        // One generator per subject: stealing a mug must not change which orders arrive.
        _random = new Random(seed);
        Manual = Manual.Create(rules.CategoryCount, rules.ShuffledManual ? new Random(seed + 1) : null);
        _factory = new ItemFactory(Manual, rules.SecondSymptomChance, new Random(seed + 2));
        Corridors = new Corridors(seed, rules.ShortcutChance, rules.SignReliability);
        Inventory = new Inventory(rules.Categories);
        Orders = new OrderBook(rules, events, new Random(seed + 3));
        Crew = new EntityCrew(rules, Corridors, Inventory, events, new Random(seed + 4));

        TapeLeft = rules.Tape;
        TimeLeft = rules.DurationSeconds;
        CountdownLeft = CountdownSeconds;
        _lastTick = (int)CountdownSeconds + 1;
        _nextItem = rules.ItemIntervalSeconds;
        _nextBlackout = rules.BlackoutIntervalSeconds;
        _nextHallShift = rules.HallShiftIntervalSeconds;
        _nextDuplicate = rules.DuplicateIntervalSeconds;
        StockShelves();
    }

    /// <summary>Rules of the shift.</summary>
    public ShiftRules Rules { get; }

    /// <summary>The classification manual of the day.</summary>
    public Manual Manual { get; }

    /// <summary>The building.</summary>
    public Corridors Corridors { get; }

    /// <summary>Shelves, register and lost objects.</summary>
    public Inventory Inventory { get; }

    /// <summary>Open orders.</summary>
    public OrderBook Orders { get; }

    /// <summary>The visitors.</summary>
    public EntityCrew Crew { get; }

    /// <summary>Where the shift is.</summary>
    public ShiftPhase Phase { get; private set; } = ShiftPhase.Countdown;

    /// <summary>Seconds until the shift starts.</summary>
    public float CountdownLeft { get; private set; }

    /// <summary>Seconds until the shift ends.</summary>
    public float TimeLeft { get; private set; }

    /// <summary>The room the manager is in.</summary>
    public RoomCoord Room { get; private set; } = RoomCoord.Home;

    /// <summary>The map of that room.</summary>
    public RoomMap Map => Corridors.RoomAt(Room);

    /// <summary>Position of the manager, in room pixels.</summary>
    public Vector2 Position { get; private set; } = new(RoomMap.Width / 2f, RoomMap.Height / 2f);

    /// <summary>Where the manager looks.</summary>
    public Side Facing { get; private set; } = Side.South;

    /// <summary>True if the manager moved in the last step.</summary>
    public bool IsWalking { get; private set; }

    /// <summary>Objects in the manager's hands.</summary>
    public IReadOnlyList<StockItem> Held => _held;

    /// <summary>The object on the catalog form, or null when the form is closed.</summary>
    public StockItem? OnForm { get; private set; }

    /// <summary>Pieces of tape left.</summary>
    public int TapeLeft { get; private set; }

    /// <summary>Arrows stuck to the floor.</summary>
    public IReadOnlyList<TapeMark> Tape => _tape;

    /// <summary>Seconds until the stamp is ready; 0 when it is.</summary>
    public float StampCooldown { get; private set; }

    /// <summary>Seconds of darkness left; 0 with the lights on.</summary>
    public float BlackoutLeft { get; private set; }

    /// <summary>The last room where an object was reported, for the HUD.</summary>
    public RoomCoord? LastSighting { get; private set; }

    /// <summary>What the use button would do now.</summary>
    public Interaction CurrentInteraction => FindInteraction();

    /// <summary>Advances the shift.</summary>
    /// <param name="deltaSeconds">Seconds since the last step.</param>
    /// <param name="command">What the player wants.</param>
    public void Update(float deltaSeconds, ManagerCommand command)
    {
        var dt = Math.Clamp(deltaSeconds, 0f, MaxStepSeconds);
        switch (Phase)
        {
            case ShiftPhase.Countdown:
                CountDown(dt);
                break;
            case ShiftPhase.Running:
                Run(dt, command);
                break;
        }
    }

    /// <summary>Debug builds: ends the shift at once, as passed or as a dismissal.</summary>
    /// <param name="passed">True to pass.</param>
    public void ForceEnd(bool passed)
    {
        if (Phase != ShiftPhase.Over)
        {
            End(passed ? EndCause.ClockedOut : EndCause.Fired, passed ? Math.Max(Orders.Filled, Rules.OrdersRequired) : Orders.Filled);
        }
    }

    private void CountDown(float dt)
    {
        CountdownLeft -= dt;
        var tick = (int)MathF.Ceiling(CountdownLeft);
        if (CountdownLeft <= 0f)
        {
            Phase = ShiftPhase.Running;
            _lastTick = ClosingTicks + 1;
            _events.Publish(new ShiftStarted());
        }
        else if (tick < _lastTick)
        {
            _lastTick = tick;
            _events.Publish(new CountdownTicked(tick));
        }
    }

    private void Run(float dt, ManagerCommand command)
    {
        StampCooldown = MathF.Max(0f, StampCooldown - dt);
        if (OnForm is not null)
        {
            // The form needs both eyes: the manager stands still while the world goes on.
            IsWalking = false;
            FillForm(command);
        }
        else
        {
            Walk(dt, command.Direction);
            if (command.Use)
            {
                Use();
            }

            if (command.PlaceTape)
            {
                PlaceTape();
            }

            if (command.Stamp && StampCooldown <= 0f)
            {
                StampCooldown = Rules.StampCooldownSeconds;
                _events.Publish(new StampUsed(Position, Crew.Stamp(Room, Position)));
            }
        }

        Crew.Update(dt);
        Crew.Touch(Room, Position, TouchReach);
        Orders.Update(dt, DeliverableCategories());
        MakeObjectsAppear(dt);
        CausePhenomena(dt);
        CheckTheClock(dt);
    }

    private void CheckTheClock(float dt)
    {
        if (Orders.Complaints >= Rules.MaxComplaints)
        {
            End(EndCause.Fired, Orders.Filled);
            return;
        }

        TimeLeft = MathF.Max(0f, TimeLeft - dt);
        if (TimeLeft <= 0f)
        {
            End(EndCause.ClockedOut, Orders.Filled);
            return;
        }

        var tick = (int)MathF.Ceiling(TimeLeft);
        if (tick <= ClosingTicks && tick < _lastTick)
        {
            _lastTick = tick;
            _events.Publish(new ClosingTimeTicked(tick));
        }
    }

    private void End(EndCause cause, int delivered)
    {
        Phase = ShiftPhase.Over;
        IsWalking = false;
        OnForm = null;
        _events.Publish(new ShiftEnded(new ShiftResult(cause, delivered, Rules.OrdersRequired, Rules.StockTarget, Orders.Complaints, Inventory.Audit(_held))));
    }

    private void Walk(float dt, Vector2 direction)
    {
        var length = direction.Length();
        IsWalking = length > 0.01f;
        if (!IsWalking)
        {
            return;
        }

        if (length > 1f)
        {
            // Without this, diagonals would be 41% faster.
            direction /= length;
        }

        Facing = MathF.Abs(direction.X) >= MathF.Abs(direction.Y)
            ? (direction.X > 0f ? Side.East : Side.West)
            : (direction.Y > 0f ? Side.South : Side.North);
        Position = Map.Move(Position, direction * Rules.PlayerSpeed * dt, BodyHalfSize);
        CrossDoors();
    }

    /// <summary>Beyond the edge of the screen is the next room, entered from the opposite side.</summary>
    private void CrossDoors()
    {
        Side side;
        if (Position.X < 0f)
        {
            side = Side.West;
        }
        else if (Position.X >= RoomMap.Width)
        {
            side = Side.East;
        }
        else if (Position.Y < 0f)
        {
            side = Side.North;
        }
        else if (Position.Y >= RoomMap.Height)
        {
            side = Side.South;
        }
        else
        {
            return;
        }

        Room = Room.Neighbor(side);

        // A few pixels inside, so a trembling thumb does not bounce between two rooms.
        Position -= side.ToVector() * new Vector2(RoomMap.Width - BodyHalfSize, RoomMap.Height - BodyHalfSize);
        _events.Publish(new RoomEntered(Room));
    }

    private Interaction FindInteraction()
    {
        if (Phase != ShiftPhase.Running || OnForm is not null)
        {
            return default;
        }

        var loose = NearestLoose();
        if (loose is not null && _held.Count < Hands)
        {
            return new Interaction(InteractionKind.PickUp, loose.Item);
        }

        var station = Room.IsHome
            ? StoreroomPlan.Stations.Where(candidate => candidate.DistanceTo(Position) <= StationReach).MinBy(candidate => candidate.DistanceTo(Position))
            : null;
        var atStation = station?.Kind switch
        {
            StationKind.Desk => AtDesk(),
            StationKind.Counter => AtCounter(),
            StationKind.Shelf => AtShelf(Inventory.ShelfOf(station.Category!.Value)),
            _ => default,
        };

        return atStation.Kind == InteractionKind.None && loose is not null ? Deny(DenialReason.HandsFull) : atStation;
    }

    private Interaction AtDesk()
    {
        if (_held.Count == 0)
        {
            return default;
        }

        if (_held.FirstOrDefault(item => item.Label is null) is { } unlabeled)
        {
            return new Interaction(InteractionKind.Catalog, unlabeled);
        }

        if (_held.FirstOrDefault(item => item.IsDamaged) is { } damaged)
        {
            return TapeLeft > 0 ? new Interaction(InteractionKind.Repair, damaged) : Deny(DenialReason.NoTape);
        }

        // Second thoughts are allowed.
        return new Interaction(InteractionKind.Catalog, _held[0]);
    }

    private Interaction AtCounter()
    {
        if (_held.Count == 0)
        {
            return default;
        }

        if (_held.FirstOrDefault(item => Orders.Matching(item) is not null) is { } match)
        {
            return new Interaction(InteractionKind.Deliver, match);
        }

        if (_held.Any(item => item.Label is null))
        {
            return Deny(DenialReason.NeedsLabel);
        }

        return Deny(_held.Any(item => item.IsDamaged) ? DenialReason.NeedsRepair : DenialReason.NoSuchOrder);
    }

    private Interaction AtShelf(Shelf? shelf)
    {
        if (shelf is null)
        {
            return default;
        }

        if (_held.FirstOrDefault(item => item.Label == shelf.Category) is { } fitting)
        {
            return shelf.IsFull ? Deny(DenialReason.ShelfFull) : new Interaction(InteractionKind.Store, fitting, shelf);
        }

        if (_held.Count < Hands && shelf.NextToTake() is { } next)
        {
            return new Interaction(InteractionKind.Take, next, shelf);
        }

        return _held.Count == 0 ? default : Deny(_held.Any(item => item.Label is null) ? DenialReason.NeedsLabel : DenialReason.WrongShelf);
    }

    private static Interaction Deny(DenialReason reason) => new(InteractionKind.Denied, Reason: reason);

    private void Use()
    {
        var (kind, item, shelf, reason) = FindInteraction();
        switch (kind)
        {
            case InteractionKind.PickUp:
                Inventory.Loose.RemoveAll(loose => loose.Item == item);
                _held.Add(item!);
                _events.Publish(new ItemPickedUp(Position));
                break;
            case InteractionKind.Catalog:
                OnForm = item;
                break;
            case InteractionKind.Repair:
                item!.IsDamaged = false;
                TapeLeft--;
                _events.Publish(new ItemRepaired());
                break;
            case InteractionKind.Store:
                _held.Remove(item!);
                shelf!.Put(item!);
                _events.Publish(new ItemStored(shelf.Category));
                break;
            case InteractionKind.Take:
                shelf!.Remove(item!);
                _held.Add(item!);
                _events.Publish(new ItemTaken(shelf.Category));
                break;
            case InteractionKind.Deliver:
                Deliver(item!);
                break;
            case InteractionKind.Denied:
                _events.Publish(new ActionDenied(reason!.Value));
                break;
        }
    }

    private void Deliver(StockItem item)
    {
        if (item.Label != item.TrueCategory)
        {
            // The customer notices what the manager did not. The object comes back unlabeled.
            item.Label = null;
            Inventory.Unregister(item);
            _events.Publish(new OrderReturned());
            return;
        }

        Orders.Fill(Orders.Matching(item)!);
        Inventory.Unregister(item);
        _held.Remove(item);
        _events.Publish(new OrderFilled(Orders.Filled));
    }

    private void FillForm(ManagerCommand command)
    {
        if (command.CloseForm)
        {
            OnForm = null;
        }
        else if (command.Label is { } label && Inventory.ShelfOf(label) is not null)
        {
            OnForm!.Label = label;
            Inventory.Register(OnForm);
            OnForm = null;
            _events.Publish(new ItemLabeled(label));
        }
    }

    private void PlaceTape()
    {
        if (TapeLeft <= 0)
        {
            _events.Publish(new ActionDenied(DenialReason.NoTape));
            return;
        }

        TapeLeft--;
        _tape.Add(new TapeMark(Room, Position, Facing));
        Corridors.Pin(Room);
        _events.Publish(new TapePlaced(Position));
    }

    private LooseItem? NearestLoose() => Inventory.Loose
        .Where(loose => loose.Room == Room && Vector2.Distance(loose.Position, Position) <= PickUpReach)
        .MinBy(loose => Vector2.Distance(loose.Position, Position));

    /// <summary>True categories of everything that could still be delivered.</summary>
    private List<Category> DeliverableCategories()
    {
        var categories = new List<Category>();
        foreach (var shelf in Inventory.Shelves)
        {
            categories.AddRange(shelf.Items.Where(item => !item.IsDamaged).Select(item => item.TrueCategory));
        }

        categories.AddRange(Inventory.Loose.Where(loose => !loose.Item.IsDamaged).Select(loose => loose.Item.TrueCategory));
        categories.AddRange(_held.Where(item => !item.IsDamaged).Select(item => item.TrueCategory));
        return categories;
    }

    private void StockShelves()
    {
        for (var i = 0; i < Rules.StartingStock; i++)
        {
            // Spread over the shelves in turns, already labeled by whoever worked here before.
            var shelf = Inventory.Shelves[i % Inventory.Shelves.Count];
            var item = _factory.Create(shelf.Category);
            item.Label = item.TrueCategory;
            Inventory.Register(item);
            shelf.Put(item);
        }

        // Something to look for from the first second.
        for (var i = 0; i < 3; i++)
        {
            DropRandomItem();
        }
    }

    private void MakeObjectsAppear(float dt)
    {
        _nextItem -= dt;
        if (_nextItem <= 0f)
        {
            _nextItem = Rules.ItemIntervalSeconds;
            if (Inventory.Loose.Count < Rules.MaxLoose)
            {
                DropRandomItem();
            }
        }
    }

    private void DropRandomItem()
    {
        // Any room within range except the storeroom and the one the player is looking at.
        RoomCoord room;
        do
        {
            room = new RoomCoord(_random.Next(-Rules.ItemRange, Rules.ItemRange + 1), _random.Next(-Rules.ItemRange, Rules.ItemRange + 1));
        }
        while (room.IsHome || room == Room || room.DistanceFromHome > Rules.ItemRange);

        var cells = Corridors.RoomAt(room).FreeCells().ToArray();
        Inventory.Loose.Add(new LooseItem(_factory.Create(), room, RoomMap.CenterOf(cells[_random.Next(cells.Length)])));
        LastSighting = room;
        _events.Publish(new ItemAppeared(room));
    }

    private void CausePhenomena(float dt)
    {
        if (BlackoutLeft > 0f)
        {
            BlackoutLeft = MathF.Max(0f, BlackoutLeft - dt);
            if (BlackoutLeft <= 0f)
            {
                _events.Publish(new BlackoutChanged(false));
            }
        }

        if (IsDue(ref _nextBlackout, Rules.BlackoutIntervalSeconds, dt))
        {
            BlackoutLeft = Rules.BlackoutSeconds;
            _events.Publish(new BlackoutChanged(true));
        }

        if (IsDue(ref _nextHallShift, Rules.HallShiftIntervalSeconds, dt))
        {
            ShiftHalls();
        }

        if (IsDue(ref _nextDuplicate, Rules.DuplicateIntervalSeconds, dt))
        {
            DuplicateSomething();
        }
    }

    /// <summary>Runs a repeating clock; true when it rings. An interval of 0 never rings.</summary>
    private static bool IsDue(ref float left, float interval, float dt)
    {
        if (interval <= 0f)
        {
            return false;
        }

        left -= dt;
        if (left > 0f)
        {
            return false;
        }

        left += interval;
        return true;
    }

    private void ShiftHalls()
    {
        Corridors.Shift(Crew.Entities.Select(entity => entity.Room).Append(Room));

        // An object must never end up inside a wall that was not there before.
        foreach (var loose in Inventory.Loose)
        {
            loose.Position = Corridors.RoomAt(loose.Room).NearestFree(loose.Position);
        }

        _events.Publish(new HallsShifted());
    }

    private void DuplicateSomething()
    {
        var shelves = Inventory.Shelves.Where(shelf => shelf.Items.Count > 0 && !shelf.IsFull).ToArray();
        if (shelves.Length == 0)
        {
            return;
        }

        var shelf = shelves[_random.Next(shelves.Length)];
        shelf.Put(_factory.Duplicate(shelf.Items[_random.Next(shelf.Items.Count)]));
        _events.Publish(new ItemDuplicated(shelf.Category));
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Core.Entities;

/// <summary>
/// Sends the entities and moves them, in every room and not only in the one on screen. Each entity
/// is a small state machine: approach, work, (move), leave, (hide).
/// </summary>
public sealed class EntityCrew
{
    /// <summary>Distance between two packing peanuts.</summary>
    private const float CrumbSpacing = 70f;

    /// <summary>How long the trail of the Borrower lasts.</summary>
    private const float CrumbSeconds = 45f;

    /// <summary>How long a stamped entity stands still.</summary>
    private const float StunSeconds = 1.6f;

    private readonly ShiftRules _rules;
    private readonly Corridors _corridors;
    private readonly Inventory _inventory;
    private readonly IEventBus _events;
    private readonly Random _random;
    private readonly List<Entity> _entities = new();
    private readonly List<Crumb> _crumbs = new();
    private float _time;
    private float _nextVisit;

    /// <summary>Prepares the crew.</summary>
    /// <param name="rules">Rules of the shift.</param>
    /// <param name="corridors">The building.</param>
    /// <param name="inventory">What there is to steal.</param>
    /// <param name="events">Where their deeds are announced.</param>
    /// <param name="random">Source of chance.</param>
    public EntityCrew(ShiftRules rules, Corridors corridors, Inventory inventory, IEventBus events, Random random)
    {
        _rules = rules;
        _corridors = corridors;
        _inventory = inventory;
        _events = events;
        _random = random;
        _nextVisit = rules.EntityIntervalSeconds * 0.8f;
    }

    /// <summary>Entities in the building.</summary>
    public IReadOnlyList<Entity> Entities => _entities;

    /// <summary>Packing peanuts on the floor.</summary>
    public IReadOnlyList<Crumb> Crumbs => _crumbs;

    /// <summary>Advances every entity.</summary>
    /// <param name="dt">Seconds since the last step.</param>
    public void Update(float dt)
    {
        _time += dt;
        _crumbs.RemoveAll(crumb => crumb.ExpiresAt <= _time);
        SendVisitors(dt);
        foreach (var entity in _entities)
        {
            UpdateEntity(entity, dt);
        }

        _entities.RemoveAll(entity => entity.State == EntityState.Gone);
    }

    /// <summary>Makes a visitor appear now. Used by the clock and by the tests.</summary>
    /// <param name="kind">Which one.</param>
    /// <param name="door">Through which door.</param>
    public Entity Send(EntityKind kind, Side door)
    {
        var entity = new Entity(EntityCatalog.Get(kind), door);
        _entities.Add(entity);
        _events.Publish(new EntityArrived(kind, door));
        ChooseShelf(entity);
        return entity;
    }

    /// <summary>Stamps every entity within reach.</summary>
    /// <param name="room">Room of the stamp.</param>
    /// <param name="position">Center of the stamp.</param>
    /// <returns>How many were hit.</returns>
    public int Stamp(RoomCoord room, Vector2 position)
    {
        var hits = 0;
        foreach (var entity in _entities)
        {
            if (entity.State != EntityState.Stunned && entity.Room == room && Vector2.Distance(entity.Position, position) <= _rules.StampRadius)
            {
                Stop(entity);
                entity.State = EntityState.Stunned;
                entity.Timer = StunSeconds;
                hits++;
            }
        }

        return hits;
    }

    /// <summary>A hand on the shoulder: an entity that carries something drops it and leaves.</summary>
    /// <param name="room">Room of the manager.</param>
    /// <param name="position">Position of the manager.</param>
    /// <param name="reach">Distance that counts as a touch.</param>
    public void Touch(RoomCoord room, Vector2 position, float reach)
    {
        foreach (var entity in _entities)
        {
            if (entity.Carried is not null && entity.Room == room && Vector2.Distance(entity.Position, position) <= reach)
            {
                Stop(entity);
                Leave(entity, 1);
            }
        }
    }

    private void SendVisitors(float dt)
    {
        if (_rules.Entities.Count == 0 || _rules.EntityIntervalSeconds <= 0f)
        {
            return;
        }

        _nextVisit -= dt;
        if (_nextVisit <= 0f && _entities.Count < _rules.MaxEntities)
        {
            // A little irregular, so nobody can set a watch by them.
            _nextVisit = _rules.EntityIntervalSeconds * (0.8f + 0.4f * (float)_random.NextDouble());
            Send(_rules.Entities[_random.Next(_rules.Entities.Count)], (Side)_random.Next(4));
        }
    }

    private void UpdateEntity(Entity entity, float dt)
    {
        switch (entity.State)
        {
            case EntityState.Stunned:
                entity.Timer -= dt;
                if (entity.Timer <= 0f)
                {
                    Leave(entity, 1);
                }

                break;
            case EntityState.Working:
                Work(entity, dt);
                break;
            default:
                if (Walk(entity, dt))
                {
                    Arrive(entity);
                }

                break;
        }
    }

    /// <summary>Walks from cell center to cell center; true once the goal is reached.</summary>
    private bool Walk(Entity entity, float dt)
    {
        var room = _corridors.RoomAt(entity.Room);
        var speed = (entity.Carried is null ? entity.Profile.Speed : entity.Profile.CarryingSpeed) * _rules.EntitySpeedFactor;
        var distance = speed * dt;
        DropCrumbs(entity, distance);
        while (distance > 0f)
        {
            if (entity.Cell == entity.NextCell)
            {
                if (RoomPaths.NextStep(room, entity.Cell, entity.Goal) is not { } next)
                {
                    return true;
                }

                entity.NextCell = next;
            }

            var target = RoomMap.CenterOf(entity.NextCell);
            var left = Vector2.Distance(entity.Position, target);
            if (left > distance)
            {
                entity.Position += (target - entity.Position) / left * distance;
                return false;
            }

            // The rest of the distance is spent on the next cell: no cell is ever skipped.
            entity.Position = target;
            entity.Cell = entity.NextCell;
            distance -= left;
        }

        return false;
    }

    private void Arrive(Entity entity)
    {
        switch (entity.State)
        {
            case EntityState.Approaching:
                if (entity.TargetShelf is { Items.Count: > 0 })
                {
                    entity.State = EntityState.Working;
                    entity.Timer = entity.Profile.WorkSeconds;
                }
                else
                {
                    ChooseShelf(entity);
                }

                break;
            case EntityState.Moving:
                PutDown(entity);
                break;
            case EntityState.Leaving:
                CrossDoor(entity);
                break;
            case EntityState.Hiding:
                Drop(entity);
                entity.State = EntityState.Gone;
                break;
        }
    }

    private void Work(Entity entity, float dt)
    {
        var shelf = entity.TargetShelf!;
        if (shelf.Items.Count == 0)
        {
            // The manager was faster.
            ChooseShelf(entity);
            return;
        }

        entity.Timer -= dt;
        if (entity.Timer > 0f)
        {
            return;
        }

        entity.DeedsLeft--;
        if (entity.Kind == EntityKind.Gnawer)
        {
            if (shelf.Items.FirstOrDefault(item => !item.IsDamaged) is { } victim)
            {
                victim.IsDamaged = true;
                _events.Publish(new ItemGnawed(shelf.Category));
            }

            ChooseShelf(entity);
            return;
        }

        var item = shelf.Items[_random.Next(shelf.Items.Count)];
        shelf.Remove(item);
        entity.Carried = item;
        if (entity.Kind == EntityKind.Borrower)
        {
            Leave(entity, 1 + _random.Next(2));
            return;
        }

        var others = _inventory.Shelves.Where(other => other != shelf && !other.IsFull).ToArray();
        if (others.Length == 0)
        {
            // Nowhere to put it: even the Rearranger gives up.
            shelf.Put(item);
            entity.Carried = null;
            Leave(entity, 1);
            return;
        }

        entity.TargetShelf = others[_random.Next(others.Length)];
        entity.Goal = StoreroomPlan.ShelfOf(entity.TargetShelf.Category).Front;
        entity.State = EntityState.Moving;
    }

    private void PutDown(Entity entity)
    {
        var shelf = entity.TargetShelf!;
        if (shelf.IsFull)
        {
            Drop(entity);
        }
        else
        {
            shelf.Put(entity.Carried!);
            entity.Carried = null;
            _events.Publish(new ItemMisplaced(shelf.Category));
        }

        ChooseShelf(entity);
    }

    /// <summary>Goes for a shelf with something on it; leaves if it is tired or there is nothing.</summary>
    private void ChooseShelf(Entity entity)
    {
        var shelves = _inventory.Shelves
            .Where(shelf => entity.Kind == EntityKind.Gnawer ? shelf.Items.Any(item => !item.IsDamaged) : shelf.Items.Count > 0)
            .ToArray();
        if (entity.DeedsLeft <= 0 || shelves.Length == 0)
        {
            Leave(entity, 1);
            return;
        }

        entity.TargetShelf = shelves[_random.Next(shelves.Length)];
        entity.Goal = StoreroomPlan.ShelfOf(entity.TargetShelf.Category).Front;
        entity.State = EntityState.Approaching;
    }

    private void Leave(Entity entity, int rooms)
    {
        entity.State = EntityState.Leaving;
        entity.RoomsLeft = rooms;
        ChooseExit(entity, null);
    }

    private void ChooseExit(Entity entity, Side? cameFrom)
    {
        var room = _corridors.RoomAt(entity.Room);

        // Never through the storeroom again: a thief that walks back in is just an employee.
        var exits = Sides.All
            .Where(side => room.IsOpen(side) && side != cameFrom && !entity.Room.Neighbor(side).IsHome)
            .ToArray();
        if (exits.Length == 0)
        {
            Hide(entity);
            return;
        }

        entity.Exit = exits[_random.Next(exits.Length)];
        entity.Goal = RoomMap.DoorCell(entity.Exit);
    }

    private void CrossDoor(Entity entity)
    {
        if (entity.Carried is null)
        {
            // Without loot it simply fades away in the doorway.
            entity.State = EntityState.Gone;
            return;
        }

        if (entity.Room.IsHome)
        {
            _events.Publish(new ItemStolen(entity.Exit));
        }

        entity.Room = entity.Room.Neighbor(entity.Exit);
        entity.Cell = RoomMap.DoorCell(entity.Exit.Opposite());
        entity.NextCell = entity.Cell;
        entity.Position = RoomMap.CenterOf(entity.Cell);
        entity.RoomsLeft--;
        if (entity.RoomsLeft <= 0)
        {
            Hide(entity);
        }
        else
        {
            ChooseExit(entity, entity.Exit.Opposite());
        }
    }

    private void Hide(Entity entity)
    {
        var cells = _corridors.RoomAt(entity.Room).FreeCells().ToArray();
        entity.Goal = cells[_random.Next(cells.Length)];
        entity.State = EntityState.Hiding;
    }

    private void Stop(Entity entity)
    {
        var dropped = entity.Carried is not null;
        Drop(entity);
        _events.Publish(new EntityStopped(entity.Kind, entity.Position, dropped));
    }

    private void Drop(Entity entity)
    {
        if (entity.Carried is { } item)
        {
            // Away from the doorway, where the manager would trip over it into the next room.
            var margin = new Vector2(RoomMap.CellSize * 1.5f);
            var position = Vector2.Clamp(entity.Position, margin, new Vector2(RoomMap.Width, RoomMap.Height) - margin);
            _inventory.Loose.Add(new LooseItem(item, entity.Room, position));
            entity.Carried = null;
        }
    }

    private void DropCrumbs(Entity entity, float distance)
    {
        if (entity.Kind != EntityKind.Borrower || entity.Carried is null)
        {
            return;
        }

        entity.CrumbDistance += distance;
        if (entity.CrumbDistance >= CrumbSpacing)
        {
            entity.CrumbDistance -= CrumbSpacing;
            _crumbs.Add(new Crumb(entity.Room, entity.Position, _time + CrumbSeconds));
        }
    }
}

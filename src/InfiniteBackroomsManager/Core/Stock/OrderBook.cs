using System;
using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Shifts;

namespace InfiniteBackroomsManager.Core.Stock;

/// <summary>Somebody, somewhere, needs an object of a category. Nobody asks why.</summary>
public sealed class Order
{
    /// <summary>Creates an order.</summary>
    /// <param name="category">What is needed.</param>
    /// <param name="seconds">Time to deliver it.</param>
    public Order(Category category, float seconds)
    {
        Category = category;
        TotalSeconds = seconds;
        SecondsLeft = seconds;
    }

    /// <summary>What is needed.</summary>
    public Category Category { get; }

    /// <summary>Time given at the start.</summary>
    public float TotalSeconds { get; }

    /// <summary>Time left; at zero the order becomes a complaint.</summary>
    public float SecondsLeft { get; internal set; }
}

/// <summary>The open orders of a shift: when new ones arrive and which ones expire.</summary>
public sealed class OrderBook
{
    /// <summary>Most orders open at the same time (the HUD has room for these).</summary>
    public const int MaxOpen = 3;

    private readonly List<Order> _open = new();
    private readonly ShiftRules _rules;
    private readonly IEventBus _events;
    private readonly Random _random;
    private float _nextOrder;

    /// <summary>Opens the book.</summary>
    /// <param name="rules">Rules of the shift.</param>
    /// <param name="events">Where new and missed orders are announced.</param>
    /// <param name="random">Source of chance.</param>
    public OrderBook(ShiftRules rules, IEventBus events, Random random)
    {
        _rules = rules;
        _events = events;
        _random = random;
        _nextOrder = rules.FirstOrderSeconds;
    }

    /// <summary>Open orders, oldest first.</summary>
    public IReadOnlyList<Order> Open => _open;

    /// <summary>Orders delivered so far.</summary>
    public int Filled { get; private set; }

    /// <summary>Orders that expired.</summary>
    public int Complaints { get; private set; }

    /// <summary>Advances the clocks.</summary>
    /// <param name="dt">Seconds since the last step.</param>
    /// <param name="available">Categories of the objects that exist and could still be delivered, one entry per object.</param>
    public void Update(float dt, IReadOnlyList<Category> available)
    {
        for (var i = _open.Count - 1; i >= 0; i--)
        {
            _open[i].SecondsLeft -= dt;
            if (_open[i].SecondsLeft <= 0f)
            {
                var order = _open[i];
                _open.RemoveAt(i);
                Complaints++;
                _events.Publish(new OrderMissed(order.Category, Complaints));
            }
        }

        _nextOrder -= dt;
        if (_nextOrder > 0f || _open.Count >= MaxOpen)
        {
            return;
        }

        // Only what exists somewhere is ordered, and not twice what exists once: an order that
        // cannot be filled would be a punishment for nothing.
        var free = available.ToList();
        foreach (var order in _open)
        {
            free.Remove(order.Category);
        }

        if (free.Count == 0)
        {
            return;
        }

        var category = free[_random.Next(free.Count)];
        _open.Add(new Order(category, _rules.OrderSeconds));
        _nextOrder = _rules.OrderIntervalSeconds;
        _events.Publish(new OrderPlaced(category));
    }

    /// <summary>The oldest open order an object could fill, judging by its label.</summary>
    /// <param name="item">The object.</param>
    public Order? Matching(StockItem item) =>
        item.IsDeliverable ? _open.FirstOrDefault(order => order.Category == item.Label) : null;

    /// <summary>Closes a delivered order.</summary>
    /// <param name="order">The order.</param>
    public void Fill(Order order)
    {
        _open.Remove(order);
        Filled++;
    }
}

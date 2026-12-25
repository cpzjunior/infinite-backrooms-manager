using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using InfiniteBackroomsManager.Core.Halls;

namespace InfiniteBackroomsManager.Core.Stock;

/// <summary>The objects on one shelf.</summary>
public sealed class Shelf
{
    /// <summary>Most objects a shelf holds.</summary>
    public const int Capacity = 6;

    private readonly List<StockItem> _items = new();

    /// <summary>Creates an empty shelf.</summary>
    /// <param name="category">What belongs on it.</param>
    public Shelf(Category category)
    {
        Category = category;
    }

    /// <summary>What belongs on it.</summary>
    public Category Category { get; }

    /// <summary>What is on it, right or wrong.</summary>
    public IReadOnlyList<StockItem> Items => _items;

    /// <summary>True if nothing else fits.</summary>
    public bool IsFull => _items.Count >= Capacity;

    /// <summary>Puts an object on the shelf.</summary>
    /// <param name="item">The object.</param>
    public void Put(StockItem item) => _items.Add(item);

    /// <summary>Removes an object.</summary>
    /// <param name="item">The object.</param>
    public void Remove(StockItem item) => _items.Remove(item);

    /// <summary>
    /// The object a hand should take first: what does not belong here, then what has no label,
    /// then what is damaged, then anything. The player fixes problems without a menu.
    /// </summary>
    public StockItem? NextToTake() => _items
        .OrderByDescending(item => item.Label is { } label && label != Category)
        .ThenByDescending(item => item.Label is null)
        .ThenByDescending(item => item.IsDamaged)
        .FirstOrDefault();
}

/// <summary>An object lying on the floor of some room.</summary>
public sealed class LooseItem
{
    /// <summary>Drops an object.</summary>
    /// <param name="item">The object.</param>
    /// <param name="room">Which room.</param>
    /// <param name="position">Where in the room, in room pixels.</param>
    public LooseItem(StockItem item, RoomCoord room, Vector2 position)
    {
        Item = item;
        Room = room;
        Position = position;
    }

    /// <summary>The object.</summary>
    public StockItem Item { get; }

    /// <summary>Which room it is in.</summary>
    public RoomCoord Room { get; }

    /// <summary>Where in the room. It changes only if a shift puts a wall there.</summary>
    public Vector2 Position { get; set; }
}

/// <summary>What the auditors found at the end of a shift.</summary>
/// <param name="Correct">Objects on the right shelf, labeled and intact.</param>
/// <param name="Misfiled">Objects on a shelf where they do not belong.</param>
/// <param name="Unregistered">Objects on a shelf without a label.</param>
/// <param name="Damaged">Damaged objects on the right shelf.</param>
/// <param name="Missing">Objects in the register that are neither on a shelf, nor delivered, nor in the manager's hands.</param>
public readonly record struct AuditReport(int Correct, int Misfiled, int Unregistered, int Damaged, int Missing)
{
    /// <summary>Everything that does not match the paperwork.</summary>
    public int Discrepancies => Misfiled + Unregistered + Damaged + Missing;
}

/// <summary>
/// The stock of the shift: what is really on the shelves and, separately, the register of what
/// should be there. The audit is the difference between the two.
/// </summary>
public sealed class Inventory
{
    private readonly HashSet<StockItem> _register = new();

    /// <summary>Installs one empty shelf per category in use.</summary>
    /// <param name="categories">Categories in use.</param>
    public Inventory(IEnumerable<Category> categories)
    {
        Shelves = categories.OrderBy(category => category).Select(category => new Shelf(category)).ToArray();
    }

    /// <summary>The shelves in use.</summary>
    public IReadOnlyList<Shelf> Shelves { get; }

    /// <summary>Objects lying around, in the storeroom or anywhere else.</summary>
    public List<LooseItem> Loose { get; } = new();

    /// <summary>How many cataloged objects should exist right now.</summary>
    public int RegisteredCount => _register.Count;

    /// <summary>The shelf of a category, or null if the category is not in use.</summary>
    /// <param name="category">Which category.</param>
    public Shelf? ShelfOf(Category category) => Shelves.FirstOrDefault(shelf => shelf.Category == category);

    /// <summary>Writes an object into the register. From now on the audit expects it.</summary>
    /// <param name="item">A labeled object.</param>
    public void Register(StockItem item) => _register.Add(item);

    /// <summary>Crosses an object out: it was delivered, or its label was wrong.</summary>
    /// <param name="item">The object.</param>
    public void Unregister(StockItem item) => _register.Remove(item);

    /// <summary>Compares the shelves with the register.</summary>
    /// <param name="inHand">Objects the manager is holding: accounted for, but not stored.</param>
    public AuditReport Audit(IReadOnlyCollection<StockItem> inHand)
    {
        int correct = 0, misfiled = 0, unregistered = 0, damaged = 0;
        var accounted = new HashSet<StockItem>(inHand);
        foreach (var shelf in Shelves)
        {
            foreach (var item in shelf.Items)
            {
                accounted.Add(item);
                if (item.TrueCategory != shelf.Category)
                {
                    misfiled++;
                }
                else if (item.Label is null)
                {
                    unregistered++;
                }
                else if (item.IsDamaged)
                {
                    damaged++;
                }
                else
                {
                    correct++;
                }
            }
        }

        return new AuditReport(correct, misfiled, unregistered, damaged, _register.Count(item => !accounted.Contains(item)));
    }
}

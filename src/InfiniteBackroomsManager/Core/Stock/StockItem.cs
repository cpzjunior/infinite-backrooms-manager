using System;
using System.Collections.Generic;
using System.Linq;

namespace InfiniteBackroomsManager.Core.Stock;

/// <summary>Shelves of the storeroom. The number of each value is its shelf in the plan.</summary>
public enum Category
{
    /// <summary>Objects with nothing wrong, as far as anybody can tell.</summary>
    Ordinary,

    /// <summary>Objects that breathe.</summary>
    Living,

    /// <summary>Objects that drip.</summary>
    Damp,

    /// <summary>Objects that hum.</summary>
    Humming,

    /// <summary>Objects that exist more than once at a time.</summary>
    Paradoxical,
}

/// <summary>What can be observed in an object. One object may show several.</summary>
[Flags]
public enum Symptoms
{
    /// <summary>Nothing unusual.</summary>
    None = 0,

    /// <summary>It breathes.</summary>
    Breathes = 1,

    /// <summary>It drips, although nothing in it is wet.</summary>
    Drips = 2,

    /// <summary>It hums like a fluorescent lamp.</summary>
    Hums = 4,

    /// <summary>It flickers between two places.</summary>
    Flickers = 8,
}

/// <summary>What the object looks like. It says nothing about its category: that is the joke.</summary>
public enum ObjectKind
{
    /// <summary>An office chair.</summary>
    Chair,

    /// <summary>A desk lamp.</summary>
    Lamp,

    /// <summary>A telephone.</summary>
    Phone,

    /// <summary>A wall clock.</summary>
    Clock,

    /// <summary>A coffee mug.</summary>
    Mug,

    /// <summary>A stapler.</summary>
    Stapler,

    /// <summary>A potted plant.</summary>
    Plant,

    /// <summary>A very small door.</summary>
    Door,
}

/// <summary>One object of the stock.</summary>
public sealed class StockItem
{
    /// <summary>Creates an object.</summary>
    /// <param name="id">Unique number within the shift.</param>
    /// <param name="kind">What it looks like.</param>
    /// <param name="symptoms">What can be observed in it.</param>
    /// <param name="trueCategory">Where it belongs, according to the manual of the shift.</param>
    public StockItem(int id, ObjectKind kind, Symptoms symptoms, Category trueCategory)
    {
        Id = id;
        Kind = kind;
        Symptoms = symptoms;
        TrueCategory = trueCategory;
    }

    /// <summary>Unique number within the shift.</summary>
    public int Id { get; }

    /// <summary>What it looks like.</summary>
    public ObjectKind Kind { get; }

    /// <summary>What can be observed in it.</summary>
    public Symptoms Symptoms { get; }

    /// <summary>Where it belongs. The player never sees this directly: the audit does.</summary>
    public Category TrueCategory { get; }

    /// <summary>What the player wrote on it; null while it is not cataloged.</summary>
    public Category? Label { get; set; }

    /// <summary>True after an entity chewed on it. Damaged objects cannot be delivered.</summary>
    public bool IsDamaged { get; set; }

    /// <summary>True if the object can satisfy an order.</summary>
    public bool IsDeliverable => Label is not null && !IsDamaged;
}

/// <summary>
/// The classification manual of a shift: an ordered list of categories. An object belongs to the
/// first category of the list whose symptom it shows, and to <see cref="Category.Ordinary"/> if it
/// shows none. Management likes to revise the order.
/// </summary>
public sealed class Manual
{
    private Manual(IReadOnlyList<Category> priority)
    {
        Priority = priority;
    }

    /// <summary>Categories to check, most important first. Ordinary is always the last.</summary>
    public IReadOnlyList<Category> Priority { get; }

    /// <summary>Writes the manual of a shift.</summary>
    /// <param name="categories">How many categories are in use, from 2 to 5.</param>
    /// <param name="random">Shuffles the order; null keeps the standard one.</param>
    public static Manual Create(int categories, Random? random)
    {
        var special = Enum.GetValues<Category>().Where(category => category != Category.Ordinary).Take(categories - 1).ToArray();
        random?.Shuffle(special);
        return new Manual(special.Append(Category.Ordinary).ToArray());
    }

    /// <summary>The symptom that gives a category away.</summary>
    /// <param name="category">Which category.</param>
    public static Symptoms SymptomOf(Category category) => category switch
    {
        Category.Living => Symptoms.Breathes,
        Category.Damp => Symptoms.Drips,
        Category.Humming => Symptoms.Hums,
        Category.Paradoxical => Symptoms.Flickers,
        _ => Symptoms.None,
    };

    /// <summary>The correct category for a set of symptoms.</summary>
    /// <param name="symptoms">What was observed.</param>
    public Category Classify(Symptoms symptoms)
    {
        foreach (var category in Priority)
        {
            if (category == Category.Ordinary || symptoms.HasFlag(SymptomOf(category)))
            {
                return category;
            }
        }

        return Category.Ordinary;
    }
}

/// <summary>Creates objects whose symptoms always agree with the manual.</summary>
public sealed class ItemFactory
{
    private readonly Manual _manual;
    private readonly float _secondSymptomChance;
    private readonly Random _random;
    private int _nextId;

    /// <summary>Prepares the factory.</summary>
    /// <param name="manual">Manual of the shift.</param>
    /// <param name="secondSymptomChance">0 to 1: how often an object shows a misleading second symptom.</param>
    /// <param name="random">Source of chance.</param>
    public ItemFactory(Manual manual, float secondSymptomChance, Random random)
    {
        _manual = manual;
        _secondSymptomChance = secondSymptomChance;
        _random = random;
    }

    /// <summary>Creates an object of a random category.</summary>
    public StockItem Create() => Create(_manual.Priority[_random.Next(_manual.Priority.Count)]);

    /// <summary>Creates an object of a given category.</summary>
    /// <param name="category">Where it must belong.</param>
    public StockItem Create(Category category)
    {
        var symptoms = Manual.SymptomOf(category);

        // A misleading symptom must come later in the manual; otherwise it would not mislead,
        // it would simply change the category.
        var lower = _manual.Priority
            .SkipWhile(other => other != category)
            .Skip(1)
            .Where(other => other != Category.Ordinary)
            .ToArray();
        if (lower.Length > 0 && _random.NextDouble() < _secondSymptomChance)
        {
            symptoms |= Manual.SymptomOf(lower[_random.Next(lower.Length)]);
        }

        var kinds = Enum.GetValues<ObjectKind>();
        return new StockItem(++_nextId, kinds[_random.Next(kinds.Length)], symptoms, _manual.Classify(symptoms));
    }

    /// <summary>An impossible copy of an object: identical, but without paperwork.</summary>
    /// <param name="original">The object to copy.</param>
    public StockItem Duplicate(StockItem original) => new(++_nextId, original.Kind, original.Symptoms, original.TrueCategory);
}

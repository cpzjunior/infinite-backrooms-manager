namespace InfiniteBackroomsManager.Core.Stock;

/// <summary>What an object looks like.</summary>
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

/// <summary>An object of the building. All of them are alive; most of them hide it.</summary>
public sealed class StockItem
{
    /// <summary>Creates an object.</summary>
    /// <param name="id">Any number; objects with different numbers breathe at different times.</param>
    /// <param name="kind">What it looks like.</param>
    public StockItem(int id, ObjectKind kind)
    {
        Id = id;
        Kind = kind;
    }

    /// <summary>Any number; objects with different numbers breathe at different times.</summary>
    public int Id { get; }

    /// <summary>What it looks like.</summary>
    public ObjectKind Kind { get; }

    /// <summary>True while it pretends to be an ordinary object.</summary>
    public bool IsAsleep { get; set; }
}

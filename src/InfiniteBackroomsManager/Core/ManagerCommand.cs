using System.Numerics;
using InfiniteBackroomsManager.Core.Stock;

namespace InfiniteBackroomsManager.Core;

/// <summary>
/// What the manager wants to do in this step. Keyboard, gamepad and simulation bot all produce this
/// same struct, and <see cref="WorkShift"/> applies the same limits to all of them.
/// </summary>
/// <param name="Direction">Where to walk; longer than 1 is cut to 1.</param>
/// <param name="Use">The use button went down: pick up, catalog, store, take or deliver.</param>
/// <param name="Stamp">The stamp button went down.</param>
/// <param name="PlaceTape">The tape button went down.</param>
/// <param name="Label">The category chosen on the catalog form; null while still thinking.</param>
/// <param name="CloseForm">Puts the catalog form away without writing anything.</param>
public readonly record struct ManagerCommand(
    Vector2 Direction,
    bool Use = false,
    bool Stamp = false,
    bool PlaceTape = false,
    Category? Label = null,
    bool CloseForm = false)
{
    /// <summary>Nothing pressed.</summary>
    public static readonly ManagerCommand None = new(Vector2.Zero);
}

/// <summary>Anything that can play: a device or a bot.</summary>
public interface IManagerController
{
    /// <summary>Decides what to do in this step.</summary>
    /// <param name="shift">The shift, to look at.</param>
    /// <param name="deltaSeconds">Seconds since the last step.</param>
    ManagerCommand GetCommand(WorkShift shift, float deltaSeconds);
}

using System;
using System.Collections.Generic;

namespace InfiniteBackroomsManager.Core.Halls;

/// <summary>
/// The endless building. Nothing is stored except the rooms already seen: doors and walls are
/// computed from the address of each room.
/// </summary>
/// <remarks>
/// Two ideas do the work:
/// <list type="bullet">
/// <item>Every room has a <em>way home</em>: one door that always leads to a room closer to the storeroom.
/// Follow those doors and you get back, from anywhere. All other doors are shortcuts that
/// exist or not by chance.</item>
/// <item>Every room has an <em>epoch</em>. When the corridors shift, the epoch grows and walls and
/// shortcuts are computed again. A room with tape on the floor is pinned: it keeps its epoch.</item>
/// </list>
/// </remarks>
public sealed class Corridors
{
    private readonly int _seed;
    private readonly float _shortcutChance;
    private readonly float _signReliability;
    private readonly Dictionary<RoomCoord, int> _pinned = new();
    private readonly Dictionary<RoomCoord, RoomMap> _rooms = new();
    private int _epoch;

    /// <summary>Opens the building.</summary>
    /// <param name="seed">Seed of the shift.</param>
    /// <param name="shortcutChance">0 to 1: how often two neighboring rooms are connected besides the way home.</param>
    /// <param name="signReliability">0 to 1: how many signs tell the truth.</param>
    public Corridors(int seed, float shortcutChance, float signReliability)
    {
        _seed = seed;
        _shortcutChance = shortcutChance;
        _signReliability = signReliability;
    }

    /// <summary>The room at an address.</summary>
    /// <param name="coord">Address.</param>
    public RoomMap RoomAt(RoomCoord coord)
    {
        if (!_rooms.TryGetValue(coord, out var room))
        {
            room = coord.IsHome ? RoomGenerator.BuildStoreroom() : Build(coord);
            _rooms[coord] = room;
        }

        return room;
    }

    /// <summary>The door of a room that always leads one room closer to the storeroom.</summary>
    /// <param name="coord">Any room but the storeroom.</param>
    public Side WayHome(RoomCoord coord)
    {
        if (coord.IsHome)
        {
            throw new ArgumentException("The storeroom is home already.", nameof(coord));
        }

        var horizontal = coord.X > 0 ? Side.West : Side.East;
        var vertical = coord.Y > 0 ? Side.North : Side.South;
        if (coord.X == 0)
        {
            return vertical;
        }

        // The epoch is left out on purpose: the way home survives every shift.
        return coord.Y == 0 || Noise.Unit(_seed, coord.X, coord.Y, 0, 3) < 0.5f ? horizontal : vertical;
    }

    /// <summary>True if there is a door between a room and its neighbor.</summary>
    /// <param name="coord">Address of the room.</param>
    /// <param name="side">Which side.</param>
    public bool IsOpen(RoomCoord coord, Side side)
    {
        var neighbor = coord.Neighbor(side);
        if (coord.IsHome || neighbor.IsHome || WayHome(coord) == side || WayHome(neighbor) == side.Opposite())
        {
            return true;
        }

        // Both rooms must agree about the door between them, so the question is always asked
        // from the western or northern one.
        var isFirst = side is Side.East or Side.South;
        var first = isFirst ? coord : neighbor;
        var axis = side is Side.East or Side.West ? 4 : 5;
        return Noise.Unit(_seed, first.X, first.Y, DoorEpoch(coord, neighbor), axis) < _shortcutChance;
    }

    /// <summary>True if the room has tape (or was being watched during a shift) and no longer changes.</summary>
    /// <param name="coord">Address of the room.</param>
    public bool IsPinned(RoomCoord coord) => _pinned.ContainsKey(coord);

    /// <summary>Protects a room from every shift to come.</summary>
    /// <param name="coord">Address of the room.</param>
    public void Pin(RoomCoord coord) => _pinned.TryAdd(coord, _epoch);

    /// <summary>
    /// Moves the walls of every room that is not pinned. Rooms with somebody inside are pinned
    /// first: the Backrooms only move while nobody is looking.
    /// </summary>
    /// <param name="watched">Rooms with somebody inside.</param>
    public void Shift(IEnumerable<RoomCoord> watched)
    {
        foreach (var coord in watched)
        {
            Pin(coord);
        }

        _epoch++;
        _rooms.Clear();
    }

    private RoomMap Build(RoomCoord coord)
    {
        var open = new bool[4];
        var openSides = new List<Side>();
        foreach (var side in Sides.All)
        {
            open[(int)side] = IsOpen(coord, side);
            if (open[(int)side])
            {
                openSides.Add(side);
            }
        }

        var epoch = _pinned.GetValueOrDefault(coord, _epoch);
        var sign = WayHome(coord);
        if (Noise.Unit(_seed, coord.X, coord.Y, epoch, 6) >= _signReliability)
        {
            // A lying sign still points at a real door: it should look right.
            sign = openSides[(int)(Noise.Hash(_seed, coord.X, coord.Y, epoch, 7) % (uint)openSides.Count)];
        }

        return RoomGenerator.Build(coord, _seed, epoch, open, sign);
    }

    /// <summary>
    /// The epoch of a door. A pinned room keeps its doors, so the older pin of the two rooms
    /// decides; pins only get newer, so that answer never changes again.
    /// </summary>
    private int DoorEpoch(RoomCoord a, RoomCoord b) =>
        Math.Min(_pinned.GetValueOrDefault(a, _epoch), _pinned.GetValueOrDefault(b, _epoch));
}

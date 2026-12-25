| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Corridors and entities

## The game loop

MonoGame calls `Update` and `Draw` 60 times per second. `WorkShift.Update` receives the seconds since
the last step, capped at 1/30: a slow frame slows the game down instead of letting somebody walk
through a wall. At 250 pixels per second, one step moves the manager 250 / 60 = 4.2 pixels.

`RoomMap.Move` tries each axis on its own. Walking diagonally into a wall loses only the blocked axis,
so the body slides along it. Diagonals are normalized first; otherwise they would be 41% faster
(the square root of 2).

## A building without an end

Nobody can store infinite rooms, so nothing is stored. A room is a **pure function** of three things:
the seed of the shift, its address and its epoch.

```csharp
public static uint Hash(int seed, int a, int b, int c = 0, int d = 0)
```

`Noise.Hash` mixes numbers until the result looks random, but the same input always gives the same
output. Ask it about room (-31, 47) today or after an hour of walking, and the answer is the same. The
last parameter tells questions apart: 2 is "which furniture?", 3 is "which way home?".

`RoomGenerator` turns the answer into walls: pillars, partitions, cubicles or plain clutter. Two rules
keep every room fair:

1. The two central aisles are always cleared, so all doors are connected.
2. A flood fill starts in the middle, and floor it cannot reach becomes wall. No object ever lies where
   nobody can go.

### Doors: both sides must agree

A door belongs to two rooms. If each one decided alone, you could leave through a door that does not
exist on the other side. `Corridors.IsOpen` therefore always asks the question from the western or
northern room of the pair, whichever side you are on.

### The way home

With doors placed by chance, a room could end up with no way out. So each room has one door that is
**always** open and leads to a room closer to the storeroom:

```text
(2,1) ─▶ (1,1) ─▶ (1,0) ─▶ (0,0)
```

Each step reduces the distance by one, so from (2, 1) the walk takes exactly 3 rooms, whatever the
seed. In graph terms, these doors form a *spanning tree* with the storeroom at the root. All other
doors are shortcuts (45% of the remaining pairs). The signs on the floor point at the way home, except
for the ones that lie in later shifts; even those point at a real door.

### Moving walls

When the corridors shift, a counter called **epoch** grows, and every hash that includes it changes.
That is all it takes to rebuild an infinite building. Some things stay on purpose:

- The way home ignores the epoch, so nobody is ever trapped.
- Furniture ignores it too: the water cooler still tells you where you are.
- A room with **tape** is *pinned*: it remembers its old epoch. So does any room with somebody inside,
  because the Backrooms only move while nobody is looking.

A door between a pinned room and a free one uses the older epoch of the two; otherwise a pinned
room would lose doors when its neighbor changes. Objects that would end up inside a new wall are moved
to the nearest free cell.

## Finding the way inside a room

Entities use a **breadth-first search** (`RoomPaths.NextStep`). It spreads from the goal like water,
one cell further each time, until it touches the walker; the cell that touched it is the next step. In
a room of 512 cells that is cheap enough to repeat at every cell.

## Entities

| Entity | Speed (loaded) | Time at the shelf | What it does |
|---|---|---|---|
| Borrower | 150 (165) | 3 s | Takes one object and leaves it one or two rooms away |
| Rearranger | 135 | 2.5 s | Moves up to two objects to another shelf |
| Gnawer | 110 | 5 s | Damages up to three objects |

Each one is a small **state machine**:

```text
Approaching ─▶ Working ─▶ Leaving ─▶ Gone
                  │           └─▶ Hiding ─▶ Gone   (Borrower, with loot)
                  └─▶ Moving ─▶ Approaching        (Rearranger)
any state ──stamp──▶ Stunned ─▶ Leaving
```

`EntityCrew` moves them in every room, not only in the one on screen: the theft happens even if you
are not there to see it. What makes that fair:

- An alarm and a banner announce every visit.
- The time at the shelf is time to react, and a red bar shows it.
- They are all much slower than the manager (250), so whoever notices in time can catch them.
- The Borrower leaves packing peanuts, which last 45 seconds.

## Blackouts

Several lights cannot be drawn as "dark images with a hole", because one would darken the hole of
the other. `Renderer.DrawDarkness` fills a separate image with black, *erases* it wherever light falls
and lays the result over the room. It is only a picture: the rules do not change in the dark.

Previous: [1. Architecture](../01-architecture/README.md) · Next: [3. How-to recipes](../03-how-to/README.md)

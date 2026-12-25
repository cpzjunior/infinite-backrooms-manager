| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. How the minigames work

## What all of them share

MonoGame calls `Update` 60 times per second. `Minigame.Update` receives the seconds since the last step, capped at
1/30: a slow frame slows the game down instead of letting somebody cross a wall. The order never changes:

1. The clock moves.
2. The manager walks. `Constrain` says where he may stop. Diagonals are normalized; otherwise they would be 41%
   faster (the square root of 2).
3. The stamp comes down, if the button was pressed. A miss costs 0.75 s of waiting and a hit costs 0.3 s, so
   hammering the button is a bad plan.
4. `Advance` moves everything else.
5. If time is up, `OutcomeAtTheEnd` decides: in some minigames holding out wins, in others it loses.

## The idea behind each one

| | Minigame | Technique |
|---|---|---|
| <img src="../media/images/invasion.png" alt="The manager stamps a creature away while the mug waits" width="220"> | Invasion | The mug runs from the closest creature, so the danger keeps moving |
| <img src="../media/images/hallway.png" alt="The manager runs to the green exit with the dark right behind him" width="220"> | Hallway | The dark is never more than 620 pixels behind: the chase does not cool down |
| <img src="../media/images/impostor.png" alt="A mug with legs flees among ordinary objects" width="220"> | Impostor | The living object only moves while you are more than 150 pixels away |
| <img src="../media/images/blackout.png" alt="A flashlight freezes two creatures while eyes shine in the dark" width="220"> | Blackout | A dot product tells if something is inside the cone of light |
| <img src="../media/images/telephone.png" alt="Eight telephones; four ring and two show their teeth" width="220"> | Telephone | The teeth come and go: you have to look twice |
| <img src="../media/images/chairs.png" alt="An angry chair charges along a dashed red line" width="220"> | Chairs | The aim locks 0.25 s before the charge; that instant is the time to step aside |
| <img src="../media/images/elevator.png" alt="Employees with teeth, one eye or a loose head leave the elevators" width="220"> | Elevator | Never more than two people in a row: waiting is boring |
| <img src="../media/images/fire.png" alt="Flames with faces spread over the carpet" width="220"> | Fire | Each flame lights a neighbor: growth is exponential |
| <img src="../media/images/maze.png" alt="A maze seen from above with a green door in the corner" width="220"> | Maze | A spanning tree guarantees a way between any two cells |
| <img src="../media/images/endless-meeting.png" alt="A speaker throws words such as DEADLINE at the manager" width="220"> | Endless meeting | The attacks always come in the same order: they can be learned |
| <img src="../media/images/boss-copier.png" alt="The real copier bursts into paper after the stamp" width="220"> | Copier | The real one takes part in most of the swaps; staring is not enough |
| <img src="../media/images/boss-demon.png" alt="A furious demon sweeps the room with his burning gaze" width="220"> | Demon | 0.18 s of tolerance: the player needs time to let go of the key |

On video: [Invasion](../media/videos/video-20261225-110447.mp4), [Hallway](../media/videos/video-20261225-110643.mp4), [Boss: Copier](../media/videos/video-20261225-110531.mp4).

## Inside the maze

The walls stand **between** the cells, so a cell only stores whether its east and south sides are open.
`MazeGame.Build` starts in any cell and walks to a neighbor that was not visited yet, opening the wall. Without new
neighbors it goes one step back. When there is nowhere to go back to, every cell was visited and there is exactly one
way between any two of them: a *spanning tree*. Then a few more walls fall, to make detours.

Collision does not test walls one by one. It asks which cell the manager is in and holds him back on the closed sides.
So a new wall never lands on top of him: the same rule is simply applied again.

## The cone of light

```csharp
Vector2.Dot(delta / distance, Facing) > MathF.Cos(LightHalfAngle)
```

The dot product of two vectors of length 1 is the cosine of the angle between them. If it is larger than the cosine of
half of the opening, the point is lit.

To draw it, several lights cannot be "dark images with a hole", because one would darken the hole of the other.
`Renderer.DrawDarkness` fills a separate image with black, *erases* it where there is light and lays the result over the
room.

Previous: [1. Architecture](../01-architecture/README.md) · Next: [3. How-to](../03-how-to/README.md)

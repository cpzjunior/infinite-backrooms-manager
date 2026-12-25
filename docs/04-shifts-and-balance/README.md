| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Shifts, stars and difficulty

## The career

Every shift has 1 to 3 minigames and ends with a boss. The asterisk marks the hard version:

| # | Shift | Minigames | Boss |
|---|---|---|---|
| 1 | First Day | Invasion | Copier |
| 2 | Call Center | Telephone, Hallway | Demon |
| 3 | New Hires | Elevator, Impostor | Copier |
| 4 | Angry Furniture | Chairs, Blackout | Demon |
| 5 | Fire Drill | Fire, Invasion\* | Copier\* |
| 6 | Renovation | Maze, Impostor\*, Chairs\* | Demon\* |
| 7 | Meeting Day | Meeting, Elevator\*, Hallway\* | Copier\* |
| 8 | The Grand Audit | Fire\*, Blackout\*, Meeting\* | Demon\* and Copier\* |

<img src="../media/images/career.png" alt="Career screen: eight shifts, their stars and the minigames of the selected one" width="640">

Each row is an entry of `ShiftCatalog`. A minigame is always easy the first time it shows up, and the bosses take
turns; two tests check it. Passing a shift opens the next one.

## Warnings and stars

- Losing a minigame is a warning, and the shift goes on.
- Losing to a boss is one too, and **the other** boss takes its place. Nobody leaves without beating one.
- The third warning gets you fired.

| Warnings | Stars |
|---|---|
| 0 | 3 |
| 1 | 2 |
| 2 | 1 |
| 3 | Fired |

<img src="../media/images/audit.png" alt="Approved audit report with three stars" width="640">

The best result of each shift counts. It is kept in `career.json`, in the data folder of the game.

## Quick shift

Choose a minigame or a random draw, the difficulty and whether there is a boss. In a draw, `MinigameDeck` deals the
minigames like cards: none comes back before all the others have shown up. Quick shifts give no stars.

## Difficulty measured by bots

Three simple bots played 300 games of each minigame. They differ in reaction time and attention. The table shows how
many they won (weak / medium / strong):

| Minigame | What to do | Easy | Hard |
|---|---|---|---|
| Invasion | Do not let them take the mug | 100% / 100% / 100% | 95% / 100% / 100% |
| Hallway | Get what is at the end and outrun the dark | 99% / 100% / 100% | 50% / 93% / 99% |
| Impostor | Find and stamp the living object, 3 times | 87% / 99% / 100% | 92% / 100% / 100% |
| Blackout | What you light stands still; hold out | 100% / 100% / 100% | 93% / 98% / 98% |
| Telephone | Answer the phone without teeth | 70% / 96% / 100% | 23% / 73% / 100% |
| Chairs | Make the chairs crash into each other | 93% / 95% / 94% | 86% / 92% / 90% |
| Elevator | Stamp whoever is not human | 61% / 84% / 99% | 35% / 65% / 94% |
| Fire | Stamp the flames before they take the room | 100% / 100% / 100% | 49% / 63% / 94% |
| Maze | Find 3 green doors; the walls move | 26% / 100% / 100% | 9% / 100% / 100% |
| Endless meeting | Dodge the words until the end | 88% / 95% / 97% | 74% / 88% / 94% |
| Boss: Copier | Follow the real one and stamp it, twice | 93% / 98% / 100% | 75% / 93% / 98% |
| Boss: Demon | Steal the mug; freeze when he looks | 78% / 100% / 100% | 15% / 100% / 100% |

How to read it:

- The bots tell if a minigame is possible and if the hard version is really harder. They do not tell if it is fun. An
  earlier version of this game had a first shift that every bot finished and that confused the first person who
  played it.
- In Blackout they see in the dark, so a person loses more often than the table shows.
- In Maze the weak bot stops on purpose every few steps. The bot is lost, not the maze.

## Debug mode

In Debug builds (the default of `dotnet run`), **F9** wins the current minigame and **F10** loses it. The result goes
through the normal path, so warnings, stars and the save are real. To start over, use **Reset career progress**.

Previous: [3. How-to](../03-how-to/README.md) · Next: [5. Audio](../05-audio/README.md)

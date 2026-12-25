Career (`ShiftCatalog`, `*` = level 1): 1 First Day: Invasion; boss Copier; 2 Call Center: Telephone, Hallway; boss Demon; 3 New Hires: Elevator, Impostor; boss Copier; 4 Angry Furniture: Chairs, Blackout; boss Demon; 5 Fire Drill: Fire, Invasion*; boss Copier*; 6 Renovation: Maze, Impostor*, Chairs*; boss Demon*; 7 Meeting Day: Meeting, Elevator*, Hallway*; boss Copier*; 8 The Grand Audit: Fire*, Blackout*, Meeting*; boss Demon* and Copier*. A minigame is level 0 the first time it appears; bosses alternate. A shift opens when the previous one has at least one star.

Rules (`MinigameShift`): a lost minigame is a warning and the shift goes on; a lost boss is a warning and `Minigames.OtherBoss` replaces it until one is beaten (with two bosses pending, the order is swapped); 3 warnings fire. Stars = 3 - warnings. `CareerProgress` keeps the best stars and the attempts per shift in `career.json`.

Quick shift (`QuickShiftSettings.ToPlan`): one chosen minigame or a draw of 1 to 3 from `MinigameDeck` (no repeats until all common minigames were dealt; bosses alternate), normal or hard, with or without a boss; no stars.

Win rate of 300 bot games, weak / medium / strong, easy then hard: Invasion 100% / 100% / 100%, then 95% / 100% / 100%; Hallway 99% / 100% / 100%, then 50% / 93% / 99%; Impostor 87% / 99% / 100%, then 92% / 100% / 100%; Blackout 100% / 100% / 100%, then 93% / 98% / 98%; Telephone 70% / 96% / 100%, then 23% / 73% / 100%; Chairs 93% / 95% / 94%, then 86% / 92% / 90%; Elevator 61% / 84% / 99%, then 35% / 65% / 94%; Fire 100% / 100% / 100%, then 49% / 63% / 94%; Maze 26% / 100% / 100%, then 9% / 100% / 100%; Endless meeting 88% / 95% / 97%, then 74% / 88% / 94%; Boss: Copier 93% / 98% / 100%, then 75% / 93% / 98%; Boss: Demon 78% / 100% / 100%, then 15% / 100% / 100%. Bots see in the dark, the weak one stops on purpose in the maze, and none of them measures fun.

Debug builds: F9 wins the current minigame, F10 loses it, both through the normal path.

Media: `../media/images/career.png` (career screen), `../media/images/audit.png` (audit report with three stars).

Infinite Backrooms Manager keeps all rules in `Core/`, pure C# with System.Numerics and no MonoGame reference; Scenes, Rendering, Input, Audio, UI, Localization and Settings may depend on Core, never the reverse. Core folders: Halls (addresses, rooms, doors, paths), Stock (objects, manual, shelves, register, orders), Entities, Shifts (rules, catalog, progress), Simulation (bots), Events. Input devices implement `IManagerController` and return a `ManagerCommand` (Direction, Use, Stamp, PlaceTape, Label, CloseForm); `WorkShift.Update(dt, command)` applies the rules and publishes readonly record struct events (`Core/Events/ShiftEvents.cs`) on an `EventBus`; `ShiftScene` subscribes in `Enter`, disposes in `Exit`, and turns events into sounds, particles and banners. While the catalog form is open, `CatalogForm` produces the command instead of the controller.

Patterns: composition root in `BackroomsGame.LoadContent`; scene state machine with deferred switch (`SceneManager`); entity state machine (`EntityCrew`); observer (`EventBus`); strategy (controllers); command; data catalogs (`ShiftCatalog`, `EntityCatalog`, `StoreroomPlan`); immutable `ShiftRules` changed with `with`.

`WorkShift.CurrentInteraction` is the single answer to "what does the use button do": the HUD hint, `Use()` and the bot all read it. Priority: loose object within 48 px with a free hand; then the nearest station within 46 px; then a denial.

`Inventory` separates shelves (reality) from the register (paperwork); entities change only shelves; `Audit` compares both and returns Correct, Misfiled, Unregistered, Damaged, Missing. Objects in the manager's hands are accounted for but not counted as correct.

Coordinates: `RoomCoord` unbounded, storeroom (0,0); cells 32x16; room pixels 1280x640; virtual screen 1280x720 with an 80-pixel HUD (`RoomLayout`); window with letterboxing (`Renderer`). Cell (3,2) is centered at room (140,100), screen (140,180).

Randomness: one seeded generator per subject (objects, manual, items, orders, entities); rooms use `Noise.Hash` instead of a generator. Same seed and commands give the same shift.

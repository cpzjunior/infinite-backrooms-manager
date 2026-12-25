Contribute only changes that improve Infinite Backrooms Manager's gameplay, correctness, clarity, accessibility or value as a didactic codebase.

When editing:

* Keep `Core/` free of MonoGame references; communicate between systems through `EventBus` events.
* Document every public member with `/// <summary>` (CS1591 is an error), write every `using` explicitly, keep the build free of warnings.
* Run `dotnet build` and `dotnet test`; add or update tests in `tests/` for changes in `Core/`.
* Write comments in English that explain why.
* Keep rules in `Core/WorkShift.cs`, rooms in `Core/Halls/`, stock in `Core/Stock/`, entities in `Core/Entities/`; keep shifts and entity profiles as data in their catalogs.
* Add every UI text to the table in `scripts/generate-texts.cs` in all five languages, then run `dotnet run scripts/generate-texts.cs`; never edit `Content/Lang/*.json` by hand. Latin-1 only.
* Keep the humor bureaucratic, without gore, real people or companies, or entities from other Backrooms works.
* Keep documentation in sync across `.md`, `.pt-BR.md` and `.ai.md`. Documentation must not mention or compare with other games built with the same skill.
* Back balance changes with `BalanceSimulator` and update the table in `docs/04-shifts-and-balance`.
* Add no images, sounds, music or fonts without redistribution rights.
* Keep `<Version>` in the csproj and `GameInfo.Version` equal.

Discuss significant changes in an issue first. Contributions are distributed under the MIT License.

using System.Collections.Generic;
using System.Text.Json.Serialization;
using InfiniteBackroomsManager.Core.Shifts;

namespace InfiniteBackroomsManager.Settings;

/// <summary>
/// JSON code generated at build time for the types the game reads and writes. The web and
/// Android builds remove unused code, and System.Text.Json's usual reflection does not
/// survive that. A new saved type needs a line here.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(GameSettings))]
[JsonSerializable(typeof(CareerProgress))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class GameJson : JsonSerializerContext
{
}

namespace InfiniteBackroomsManager.Core;

/// <summary>
/// Repeatable "randomness" from numbers: the same input always gives the same output. This is
/// what makes endless corridors possible without storing them. A room that nobody visits costs
/// nothing, and coming back to it finds it exactly as it was.
/// </summary>
public static class Noise
{
    /// <summary>Mixes a seed and up to four numbers into 32 well-scattered bits.</summary>
    /// <param name="seed">Seed of the shift.</param>
    /// <param name="a">First number (for example the column of a room).</param>
    /// <param name="b">Second number (for example the row of a room).</param>
    /// <param name="c">Third number.</param>
    /// <param name="d">Fourth number: use a different one for each question asked about the same room.</param>
    public static uint Hash(int seed, int a, int b, int c = 0, int d = 0)
    {
        unchecked
        {
            // Multiply and xor-shift by turns, so that neighboring rooms get unrelated values.
            var hash = 2166136261u;
            foreach (var value in new[] { seed, a, b, c, d })
            {
                hash = (hash ^ (uint)value) * 16777619u;
                hash ^= hash >> 15;
                hash *= 2246822519u;
                hash ^= hash >> 13;
            }

            return hash;
        }
    }

    /// <summary>Same as <see cref="Hash"/>, as a number from 0 up to (not including) 1.</summary>
    /// <param name="seed">Seed of the shift.</param>
    /// <param name="a">First number.</param>
    /// <param name="b">Second number.</param>
    /// <param name="c">Third number.</param>
    /// <param name="d">Fourth number.</param>
    public static float Unit(int seed, int a, int b, int c = 0, int d = 0) =>
        (Hash(seed, a, b, c, d) >> 8) / 16777216f;
}

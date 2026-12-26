using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Rendering;
using NVector2 = System.Numerics.Vector2;

namespace InfiniteBackroomsManager.Input;

/// <summary>
/// Turns two thumbs into a command: the left one walks and the right one stamps. Neither needs to
/// hit a button, so the eyes stay on the room. Apart from the devices, so it can be unit tested.
/// </summary>
public sealed class TouchManager
{
    /// <summary>The stick, which is also drawn.</summary>
    public TouchStick Stick { get; } = new(TouchLayout.IsOnStickSide);

    /// <summary>
    /// Reads the fingers of one frame. Call it on every frame of a shift, even when nothing moves,
    /// or a finger that lands in that moment would go unnoticed.
    /// </summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    public MinigameCommand Read(IReadOnlyList<TouchPoint> touches)
    {
        var push = Stick.Read(touches);
        var length = push.Length();

        // Always at full speed, like the keyboard: nobody creeps with the dark at his heels.
        var direction = length > 0f ? new NVector2(push.X, push.Y) / length : NVector2.Zero;
        return new MinigameCommand(
            direction,
            touches.Any(touch => touch.Started && TouchLayout.IsOnStampSide(touch.Position) && !TouchLayout.IsOnPause(touch.Position)));
    }
}

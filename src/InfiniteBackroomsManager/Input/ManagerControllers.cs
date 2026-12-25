using System;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Settings;
using Microsoft.Xna.Framework.Input;
using NVector2 = System.Numerics.Vector2;

namespace InfiniteBackroomsManager.Input;

/// <summary>Creates the controller that matches the player's chosen <see cref="ControlScheme"/>.</summary>
public static class ManagerControllerFactory
{
    /// <summary>Returns a controller for a scheme.</summary>
    /// <param name="scheme">Chosen device.</param>
    /// <param name="input">Shared input snapshot.</param>
    public static IManagerController Create(ControlScheme scheme, InputState input) => scheme switch
    {
        ControlScheme.Gamepad => new GamePadManagerController(input),
        _ => new KeyboardManagerController(input),
    };
}

/// <summary>Arrows or WASD to walk; E or Space to use, Q to stamp, T to place tape.</summary>
public sealed class KeyboardManagerController : IManagerController
{
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public KeyboardManagerController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public ManagerCommand GetCommand(WorkShift shift, float deltaSeconds)
    {
        var direction = NVector2.Zero;
        if (_input.IsDown(Keys.W) || _input.IsDown(Keys.Up))
        {
            direction.Y -= 1f;
        }

        if (_input.IsDown(Keys.S) || _input.IsDown(Keys.Down))
        {
            direction.Y += 1f;
        }

        if (_input.IsDown(Keys.A) || _input.IsDown(Keys.Left))
        {
            direction.X -= 1f;
        }

        if (_input.IsDown(Keys.D) || _input.IsDown(Keys.Right))
        {
            direction.X += 1f;
        }

        return new ManagerCommand(direction, _input.Pressed(Keys.E) || _input.Pressed(Keys.Space), _input.Pressed(Keys.Q), _input.Pressed(Keys.T));
    }
}

/// <summary>Left stick or D-pad to walk; A to use, X to stamp, Y to place tape.</summary>
public sealed class GamePadManagerController : IManagerController
{
    private const float DeadZone = 0.3f;
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public GamePadManagerController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public ManagerCommand GetCommand(WorkShift shift, float deltaSeconds)
    {
        // Stick Y is positive when pushed up; screen Y grows downward.
        var thumb = _input.Pad.ThumbSticks.Left;
        var direction = new NVector2(thumb.X, -thumb.Y);
        if (direction.Length() < DeadZone)
        {
            direction = new NVector2(
                (_input.IsDown(Buttons.DPadRight) ? 1f : 0f) - (_input.IsDown(Buttons.DPadLeft) ? 1f : 0f),
                (_input.IsDown(Buttons.DPadDown) ? 1f : 0f) - (_input.IsDown(Buttons.DPadUp) ? 1f : 0f));
        }

        return new ManagerCommand(direction, _input.Pressed(Buttons.A), _input.Pressed(Buttons.X), _input.Pressed(Buttons.Y));
    }
}

/// <summary>Helpers to describe a control scheme on screen.</summary>
public static class ControlSchemes
{
    /// <summary>Translation key of the scheme's name.</summary>
    /// <param name="scheme">The scheme.</param>
    public static string NameKey(ControlScheme scheme) => scheme switch
    {
        ControlScheme.Gamepad => "control.gamepad",
        ControlScheme.Keyboard => "control.keyboard",
        _ => throw new ArgumentOutOfRangeException(nameof(scheme), scheme, "Unknown control scheme."),
    };

    /// <summary>Translation key of the scheme's help line.</summary>
    /// <param name="scheme">The scheme.</param>
    public static string HelpKey(ControlScheme scheme) => NameKey(scheme) + ".help";

    /// <summary>What is printed on the use button.</summary>
    /// <param name="scheme">The scheme.</param>
    public static string UseButton(ControlScheme scheme) => scheme == ControlScheme.Gamepad ? "A" : "E";
}

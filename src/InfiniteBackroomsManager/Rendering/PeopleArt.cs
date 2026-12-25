using System;
using System.Collections.Generic;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Stock;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Rendering;

/// <summary>Draws the manager: hard hat, high-visibility vest and a clipboard nobody reads.</summary>
public static class ManagerArt
{
    private static readonly Color Ink = new(38, 32, 34);
    private static readonly Color Vest = new(246, 118, 44);
    private static readonly Color Skin = new(236, 188, 148);

    /// <summary>Draws the manager and what he carries.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center of the body on the screen.</param>
    /// <param name="facing">Where he looks.</param>
    /// <param name="isWalking">True to swing the feet.</param>
    /// <param name="held">Objects in his hands.</param>
    /// <param name="time">Seconds, for the animation.</param>
    /// <param name="scale">Size.</param>
    /// <param name="opacity">0 (invisible) to 1.</param>
    public static void Draw(Renderer renderer, Vector2 center, Side facing, bool isWalking, IReadOnlyList<StockItem> held, float time, float scale = 1f, float opacity = 1f)
    {
        var pen = new Pen(renderer, center, scale, opacity);
        var step = isWalking ? MathF.Sin(time * 14f) : 0f;
        var look = facing.ToVector();
        pen.Circle(0f, 15f, 13f, Color.Black * 0.22f);
        pen.Rect(-8f, 8f + MathF.Max(0f, -step) * -3f, 6f, 9f, Ink);
        pen.Rect(2f, 8f + MathF.Max(0f, step) * -3f, 6f, 9f, Ink);

        // Body bobs with the steps.
        pen.Shift(0f, -MathF.Abs(step) * 1.5f);
        pen.Rect(-12f, -6f, 24f, 18f, Ink);
        pen.Rect(-10.5f, -4.5f, 21f, 15f, Vest);
        pen.Rect(-10.5f, 3f, 21f, 3f, new Color(238, 240, 200));
        pen.Rect(-7f, -4.5f, 3f, 15f, new Color(238, 240, 200));
        pen.Rect(4f, -4.5f, 3f, 15f, new Color(238, 240, 200));

        pen.Circle(0f, -13f, 10.5f, Ink);
        pen.Circle(0f, -13f, 9f, Skin);
        if (facing != Side.North)
        {
            var x = look.X * 4f;
            pen.Circle(x - 3.4f, -11.5f, 1.6f, Ink);
            pen.Circle(x + 3.4f, -11.5f, 1.6f, Ink);

            // Eyebags: the job.
            pen.Rect(x - 5f, -9f, 3.4f, 1f, new Color(196, 140, 110));
            pen.Rect(x + 1.6f, -9f, 3.4f, 1f, new Color(196, 140, 110));
        }

        pen.Circle(0f, -17f, 9.5f, Ink);
        pen.Circle(0f, -17.5f, 8f, new Color(250, 214, 74));
        pen.Rect(-11.5f + look.X * 2f, -16f, 23f, 4f, Ink);
        pen.Rect(-10f + look.X * 2f, -15.3f, 20f, 2.4f, new Color(232, 188, 48));
        pen.Rect(-1.5f, -25f, 3f, 8f, new Color(255, 236, 150));

        for (var i = 0; i < held.Count; i++)
        {
            var offset = new Vector2(held.Count == 1 ? 0f : i * 22f - 11f, facing == Side.North ? -2f : 6f);
            ObjectArt.Draw(renderer, held[i], center + (offset + new Vector2(look.X * 6f, 0f)) * scale, time, 0.68f * scale);
        }
    }
}

/// <summary>Draws the entities. They are strange, not gruesome: this is still a workplace.</summary>
public static class EntityArt
{
    private static readonly Color Ink = new(24, 20, 30);

    /// <summary>Draws an entity.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="kind">Which one.</param>
    /// <param name="center">Center on the screen.</param>
    /// <param name="time">Seconds, for the animation.</param>
    /// <param name="isStunned">True while it reads its stamp.</param>
    /// <param name="scale">Size.</param>
    /// <param name="opacity">0 (invisible) to 1.</param>
    public static void Draw(Renderer renderer, EntityKind kind, Vector2 center, float time, bool isStunned, float scale = 1f, float opacity = 1f)
    {
        var pen = new Pen(renderer, center, scale, opacity);
        var moving = isStunned ? 0f : time;
        pen.Circle(0f, 16f, 14f, Color.Black * 0.25f);
        switch (kind)
        {
            case EntityKind.Borrower:
                DrawBorrower(pen, moving);
                break;
            case EntityKind.Rearranger:
                DrawRearranger(pen, moving);
                break;
            default:
                DrawGnawer(pen, moving);
                break;
        }

        if (isStunned)
        {
            pen.RotatedRect(0f, -13f, 34f, 13f, -0.2f, new Color(206, 34, 40));
            pen.RotatedRect(0f, -13f, 30f, 9f, -0.2f, new Color(250, 240, 226));
            pen.Line(-11f, -10.8f, 11f, -15.2f, 3f, new Color(206, 34, 40));
        }
    }

    /// <summary>All arms and legs, with a sack. It smiles, because it will bring everything back.</summary>
    private static void DrawBorrower(Pen pen, float time)
    {
        var step = MathF.Sin(time * 11f) * 6f;
        pen.Line(-3f, 6f, -5f + step, 18f, 3f, Ink);
        pen.Line(3f, 6f, 5f - step, 18f, 3f, Ink);
        pen.Line(-5f, -4f, -15f, 5f - step * 0.5f, 2.6f, Ink);
        pen.Line(5f, -4f, 15f, 5f + step * 0.5f, 2.6f, Ink);
        pen.Rect(-6f, -8f, 12f, 16f, Ink);
        pen.Circle(0f, -17f, 10f, Ink);
        pen.Circle(-3.8f, -19f, 3f, new Color(255, 236, 120));
        pen.Circle(3.8f, -19f, 3f, new Color(255, 236, 120));
        pen.Circle(-3.8f, -19f, 1.2f, Ink);
        pen.Circle(3.8f, -19f, 1.2f, Ink);
        for (var i = -3; i <= 3; i++)
        {
            pen.Rect(i * 2f - 0.8f, -13.4f - MathF.Abs(i) * 0.7f, 1.6f, 2.6f, Color.White);
        }

        pen.Circle(10f, -3f, 8f, new Color(98, 74, 50));
        pen.Circle(9f, -4f, 6f, new Color(134, 102, 68));
    }

    /// <summary>A polite column of drawers with gloves. Nothing it touches is ever straight again.</summary>
    private static void DrawRearranger(Pen pen, float time)
    {
        var sway = MathF.Sin(time * 5f) * 0.09f;
        pen.RotatedRect(0f, 0f, 26f, 34f, sway, Ink);
        pen.RotatedRect(0f, 0f, 22f, 30f, sway, new Color(122, 86, 158));
        for (var i = -1; i <= 1; i++)
        {
            pen.RotatedRect(-i * 10f * sway, i * 10f, 18f, 7f, sway, new Color(162, 124, 198));
            pen.Circle(-i * 10f * sway, i * 10f, 1.6f, Ink);
        }

        // The top drawer has eyes.
        pen.Circle(-5f, -11f, 3.4f, Color.White);
        pen.Circle(5f, -11f, 3.4f, Color.White);
        pen.Circle(-5f + MathF.Sin(time * 2f), -11f, 1.5f, Ink);
        pen.Circle(5f + MathF.Sin(time * 2f), -11f, 1.5f, Ink);
        var reach = MathF.Sin(time * 7f) * 4f;
        pen.Line(-12f, 0f, -20f, 4f + reach, 3f, Ink);
        pen.Line(12f, 0f, 20f, 4f - reach, 3f, Ink);
        pen.Circle(-20f, 4f + reach, 4f, new Color(246, 246, 240));
        pen.Circle(20f, 4f - reach, 4f, new Color(246, 246, 240));
    }

    /// <summary>A ball of moth and teeth. Lunch is whatever has corners.</summary>
    private static void DrawGnawer(Pen pen, float time)
    {
        var flap = MathF.Sin(time * 18f) * 0.4f;
        pen.RotatedRect(-13f, -4f, 18f, 11f, 0.5f + flap, new Color(148, 126, 98));
        pen.RotatedRect(13f, -4f, 18f, 11f, -0.5f - flap, new Color(148, 126, 98));
        pen.Circle(0f, 0f, 14f, Ink);
        pen.Circle(0f, 0f, 12.2f, new Color(176, 152, 118));
        pen.Circle(-5f, -6f, 4f, new Color(210, 52, 48));
        pen.Circle(5f, -6f, 4f, new Color(210, 52, 48));
        pen.Circle(-5f, -6f, 1.6f, Color.White);
        pen.Circle(5f, -6f, 1.6f, Color.White);
        var bite = 1f + MathF.Abs(MathF.Sin(time * 9f)) * 5f;
        pen.Rect(-8f, 1f, 16f, 2f + bite, Ink);
        for (var i = 0; i < 4; i++)
        {
            pen.Rect(-7f + i * 4f, 1f, 2.4f, 2.6f, Color.White);
            pen.Rect(-7f + i * 4f, 0.8f + bite, 2.4f, 2.4f, Color.White);
        }

        pen.Line(-4f, -12f, -9f, -20f, 1.8f, Ink);
        pen.Line(4f, -12f, 9f, -20f, 1.8f, Ink);
    }
}

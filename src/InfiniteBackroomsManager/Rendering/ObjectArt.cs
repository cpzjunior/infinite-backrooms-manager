using System;
using InfiniteBackroomsManager.Core.Stock;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Rendering;

/// <summary>
/// Draws the objects of the stock. The symptoms are animated over the object, because they are
/// the evidence the player classifies by: they must be visible on the floor, on a shelf and on
/// the form.
/// </summary>
public static class ObjectArt
{
    private static readonly Color Ink = new(44, 38, 36);
    private static readonly Color Metal = new(168, 172, 180);
    private static readonly Color DarkMetal = new(96, 100, 112);

    /// <summary>Draws an object with its symptoms, damage and label.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="item">The object.</param>
    /// <param name="center">Center on the screen.</param>
    /// <param name="time">Seconds, for the animation.</param>
    /// <param name="scale">1 is about 32 pixels tall.</param>
    /// <param name="showLabel">False where the label is drawn elsewhere.</param>
    public static void Draw(Renderer renderer, StockItem item, Vector2 center, float time, float scale = 1f, bool showLabel = true)
    {
        // Each object lives at its own rhythm; otherwise a full shelf would breathe in unison.
        var phase = time + item.Id * 0.73f;
        var size = scale;
        if (item.Symptoms.HasFlag(Symptoms.Breathes))
        {
            size *= 1f + MathF.Sin(phase * 2.6f) * 0.13f;
        }

        if (item.Symptoms.HasFlag(Symptoms.Hums))
        {
            center.X += MathF.Sin(phase * 60f) * 1.1f * scale;
        }

        if (item.Symptoms.HasFlag(Symptoms.Flickers))
        {
            var drift = new Vector2(MathF.Sin(phase * 3.1f) * 7f, MathF.Cos(phase * 2.3f) * 4f) * scale;
            DrawKind(new Pen(renderer, center + drift, size, 0.38f) { Tint = new Color(190, 90, 250), TintAmount = 0.7f }, item.Kind);
            DrawKind(new Pen(renderer, center - drift, size, 0.38f) { Tint = new Color(80, 220, 230), TintAmount = 0.7f }, item.Kind);
        }

        DrawKind(new Pen(renderer, center, size, 1f), item.Kind);
        var pen = new Pen(renderer, center, scale, 1f);
        if (item.Symptoms.HasFlag(Symptoms.Breathes))
        {
            // It is looking at you. It has always been looking at you.
            var blink = phase % 3.4f < 0.14f;
            pen.Circle(0f, 1f, 5.2f, Ink);
            pen.Circle(0f, 1f, 4.4f, blink ? new Color(140, 176, 110) : Color.White);
            if (!blink)
            {
                pen.Circle(MathF.Sin(phase * 0.9f) * 1.6f, 1f, 2.2f, Ink);
            }
        }

        if (item.Symptoms.HasFlag(Symptoms.Drips))
        {
            for (var i = 0; i < 3; i++)
            {
                var fall = (phase * 0.9f + i / 3f) % 1f;
                pen.Circle(-9f + i * 9f, 6f + fall * 14f, 2.6f * (1f - fall * 0.4f), new Color(70, 156, 236) * (1f - fall * fall));
            }

            pen.Circle(-5f, 17f, 4f, new Color(70, 156, 236) * 0.45f);
            pen.Circle(4f, 17.5f, 5f, new Color(70, 156, 236) * 0.45f);
        }

        if (item.Symptoms.HasFlag(Symptoms.Hums))
        {
            for (var i = 0; i < 2; i++)
            {
                var grow = (phase * 1.3f + i * 0.5f) % 1f;
                var color = new Color(255, 150, 40) * (1f - grow);
                foreach (var direction in new[] { -1f, 1f })
                {
                    var x = direction * (15f + grow * 8f);
                    pen.Line(x, -5f - grow * 3f, x + direction * 2.5f, 0f, 1.8f, color);
                    pen.Line(x + direction * 2.5f, 0f, x, 5f + grow * 3f, 1.8f, color);
                }
            }
        }

        if (item.IsDamaged)
        {
            // Bite marks.
            pen.Line(-11f, -10f, -3f, -2f, 2.4f, new Color(214, 50, 44));
            pen.Line(-3f, -2f, -7f, 4f, 2.4f, new Color(214, 50, 44));
            pen.Line(-7f, 4f, 3f, 12f, 2.4f, new Color(214, 50, 44));
        }

        if (showLabel && item.Label is { } label)
        {
            CategoryArt.DrawTag(renderer, label, center + new Vector2(10f, -12f) * scale, 0.5f * scale);
        }
    }

    private static void DrawKind(Pen pen, ObjectKind kind)
    {
        switch (kind)
        {
            case ObjectKind.Chair:
                pen.Rect(-9f, -16f, 18f, 14f, Ink);
                pen.Rect(-7.5f, -14.5f, 15f, 11f, new Color(72, 104, 150));
                pen.Rect(-11f, -2f, 22f, 7f, Ink);
                pen.Rect(-9.5f, -0.5f, 19f, 4f, new Color(92, 128, 178));
                pen.Rect(-1.5f, 5f, 3f, 6f, DarkMetal);
                pen.Line(0f, 11f, -9f, 15f, 2.6f, DarkMetal);
                pen.Line(0f, 11f, 9f, 15f, 2.6f, DarkMetal);
                break;
            case ObjectKind.Lamp:
                pen.Rect(-8f, 12f, 16f, 4f, Ink);
                pen.Line(0f, 12f, -5f, 0f, 2.6f, DarkMetal);
                pen.Line(-5f, 0f, 3f, -9f, 2.6f, DarkMetal);
                pen.RotatedRect(5f, -9f, 15f, 11f, 0.5f, Ink);
                pen.RotatedRect(5f, -9f, 12f, 8f, 0.5f, new Color(206, 74, 62));
                pen.Circle(9f, -4f, 3.4f, new Color(255, 236, 150));
                break;
            case ObjectKind.Phone:
                pen.Rect(-12f, -3f, 24f, 16f, Ink);
                pen.Rect(-10.5f, -1.5f, 21f, 13f, new Color(190, 60, 62));
                pen.Circle(0f, 5f, 5.5f, new Color(240, 232, 214));
                pen.Circle(0f, 5f, 2f, Ink);
                pen.Rect(-13f, -12f, 26f, 5f, Ink);
                pen.Circle(-10f, -7f, 4.5f, Ink);
                pen.Circle(10f, -7f, 4.5f, Ink);
                break;
            case ObjectKind.Clock:
                pen.Circle(0f, 0f, 15f, Ink);
                pen.Circle(0f, 0f, 12.5f, new Color(244, 240, 226));
                for (var i = 0; i < 12; i++)
                {
                    var angle = i * MathF.Tau / 12f;
                    pen.Circle(MathF.Cos(angle) * 10.2f, MathF.Sin(angle) * 10.2f, 1f, Ink);
                }

                // Always five minutes to the end of the shift.
                pen.Line(0f, 0f, -5f, -7f, 2f, Ink);
                pen.Line(0f, 0f, -3f, 6f, 2.4f, Ink);
                break;
            case ObjectKind.Mug:
                pen.Ring(10f, 1f, 6f, 3f, Ink);
                pen.Rect(-11f, -11f, 20f, 24f, Ink);
                pen.Rect(-9.5f, -9.5f, 17f, 21f, new Color(238, 234, 224));
                pen.Rect(-9.5f, -9.5f, 17f, 4f, new Color(98, 62, 40));
                pen.Rect(-9.5f, 5f, 17f, 3f, new Color(62, 146, 140));
                break;
            case ObjectKind.Stapler:
                pen.Rect(-15f, 7f, 30f, 5f, Ink);
                pen.RotatedRect(0f, 0f, 30f, 9f, -0.16f, Ink);
                pen.RotatedRect(0f, -0.5f, 27f, 6f, -0.16f, new Color(204, 48, 48));
                pen.Rect(-14f, 4f, 6f, 5f, Metal);
                break;
            case ObjectKind.Plant:
                pen.RotatedRect(-7f, -7f, 15f, 6f, 0.9f, new Color(66, 138, 74));
                pen.RotatedRect(7f, -7f, 15f, 6f, -0.9f, new Color(66, 138, 74));
                pen.RotatedRect(0f, -10f, 6f, 15f, 0f, new Color(96, 172, 92));
                pen.Rect(-9f, 0f, 18f, 5f, Ink);
                pen.Rect(-7.5f, 1f, 15f, 14f, Ink);
                pen.Rect(-6f, 2f, 12f, 11.5f, new Color(194, 108, 68));
                break;
            default:
                pen.Rect(-10f, -16f, 20f, 32f, Ink);
                pen.Rect(-8f, -14f, 16f, 28f, new Color(146, 96, 58));
                pen.Rect(-5.5f, -11f, 11f, 9f, new Color(116, 74, 44));
                pen.Rect(-5.5f, 1.5f, 11f, 9f, new Color(116, 74, 44));
                pen.Circle(5.5f, 0f, 1.8f, new Color(244, 206, 96));
                break;
        }
    }
}

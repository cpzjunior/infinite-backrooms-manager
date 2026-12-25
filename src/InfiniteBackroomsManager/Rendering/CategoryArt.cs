using System;
using InfiniteBackroomsManager.Core.Stock;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Rendering;

/// <summary>
/// Color and icon of each category. Both always appear together, so nobody has to tell
/// two colors apart to play.
/// </summary>
public static class CategoryArt
{
    private static readonly Color Ink = new(34, 30, 26);

    /// <summary>Color of a category.</summary>
    /// <param name="category">Which one.</param>
    public static Color ColorOf(Category category) => category switch
    {
        Category.Living => new Color(118, 202, 108),
        Category.Damp => new Color(92, 172, 236),
        Category.Humming => new Color(246, 160, 62),
        Category.Paradoxical => new Color(198, 128, 240),
        _ => new Color(214, 208, 190),
    };

    /// <summary>Draws the icon of a category on a colored tag.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="category">Which one.</param>
    /// <param name="center">Center on the screen.</param>
    /// <param name="scale">1 is a tag of 24 pixels.</param>
    /// <param name="opacity">0 (invisible) to 1.</param>
    public static void DrawTag(Renderer renderer, Category category, Vector2 center, float scale, float opacity = 1f)
    {
        var pen = new Pen(renderer, center, scale, opacity);
        pen.Rect(-13f, -13f, 26f, 26f, Ink);
        pen.Rect(-12f, -12f, 24f, 24f, ColorOf(category));
        switch (category)
        {
            case Category.Living:
                // An eye: it looks back.
                pen.Circle(-3f, 0f, 6f, Ink);
                pen.Circle(3f, 0f, 6f, Ink);
                pen.Circle(0f, 0f, 4.5f, Color.White);
                pen.Circle(0f, 0f, 2.2f, Ink);
                break;
            case Category.Damp:
                pen.Circle(0f, 3f, 5.5f, Ink);
                pen.RotatedRect(0f, -1.5f, 7.6f, 7.6f, MathF.PI / 4f, Ink);
                pen.Circle(2f, 4f, 1.6f, Color.White);
                break;
            case Category.Humming:
                pen.Line(-9f, 3f, -4.5f, -6f, 2.6f, Ink);
                pen.Line(-4.5f, -6f, 0f, 6f, 2.6f, Ink);
                pen.Line(0f, 6f, 4.5f, -6f, 2.6f, Ink);
                pen.Line(4.5f, -6f, 9f, 3f, 2.6f, Ink);
                break;
            case Category.Paradoxical:
                pen.Ring(-3f, -2f, 5.5f, 2f, Ink);
                pen.Ring(3f, 2f, 5.5f, 2f, Ink);
                break;
            default:
                pen.Rect(-6f, -6f, 12f, 12f, Ink);
                pen.Rect(-3.5f, -3.5f, 7f, 7f, ColorOf(category));
                break;
        }
    }
}

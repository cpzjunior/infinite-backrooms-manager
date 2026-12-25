using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Rendering;

/// <summary>
/// Draws the shapes of a character in its own small coordinate system: (0,0) is its center and
/// one unit is one pixel in the room. Position, size and opacity are applied in one place, so the
/// art code only has numbers that belong to the drawing.
/// </summary>
public sealed class Pen
{
    private readonly Renderer _renderer;
    private readonly float _scale;
    private readonly float _opacity;
    private Vector2 _center;

    /// <summary>Creates a pen.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Screen position of (0,0).</param>
    /// <param name="scale">Screen pixels per unit.</param>
    /// <param name="opacity">0 (invisible) to 1.</param>
    public Pen(Renderer renderer, Vector2 center, float scale, float opacity)
    {
        _renderer = renderer;
        _center = center;
        _scale = scale;
        _opacity = opacity;
    }

    /// <summary>Color mixed into everything drawn next (the ghosts of paradoxical objects).</summary>
    public Color Tint { get; set; } = Color.Transparent;

    /// <summary>How much of <see cref="Tint"/> is mixed in, 0 to 1.</summary>
    public float TintAmount { get; set; }

    /// <summary>Moves the origin.</summary>
    /// <param name="x">Units to the right.</param>
    /// <param name="y">Units down.</param>
    public void Shift(float x, float y) => _center += new Vector2(x, y) * _scale;

    /// <summary>Fills a rectangle.</summary>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Top edge.</param>
    /// <param name="width">Width.</param>
    /// <param name="height">Height.</param>
    /// <param name="color">Color.</param>
    public void Rect(float x, float y, float width, float height, Color color)
    {
        var corner = At(x, y);
        _renderer.FillRect(corner.X, corner.Y, width * _scale, height * _scale, Mix(color));
    }

    /// <summary>Fills a rectangle rotated around its center.</summary>
    /// <param name="x">Center.</param>
    /// <param name="y">Center.</param>
    /// <param name="width">Width.</param>
    /// <param name="height">Height.</param>
    /// <param name="rotation">Angle in radians.</param>
    /// <param name="color">Color.</param>
    public void RotatedRect(float x, float y, float width, float height, float rotation, Color color) =>
        _renderer.FillRotatedRect(At(x, y), new Vector2(width, height) * _scale, rotation, Mix(color));

    /// <summary>Fills a circle.</summary>
    /// <param name="x">Center.</param>
    /// <param name="y">Center.</param>
    /// <param name="radius">Radius.</param>
    /// <param name="color">Color.</param>
    public void Circle(float x, float y, float radius, Color color) =>
        _renderer.FillCircle(At(x, y), radius * _scale, Mix(color));

    /// <summary>Draws the outline of a circle.</summary>
    /// <param name="x">Center.</param>
    /// <param name="y">Center.</param>
    /// <param name="radius">Radius.</param>
    /// <param name="thickness">Line width.</param>
    /// <param name="color">Color.</param>
    public void Ring(float x, float y, float radius, float thickness, Color color) =>
        _renderer.DrawRing(At(x, y), radius * _scale, thickness * _scale, Mix(color));

    /// <summary>Draws a line.</summary>
    /// <param name="x1">Start.</param>
    /// <param name="y1">Start.</param>
    /// <param name="x2">End.</param>
    /// <param name="y2">End.</param>
    /// <param name="thickness">Line width.</param>
    /// <param name="color">Color.</param>
    public void Line(float x1, float y1, float x2, float y2, float thickness, Color color) =>
        _renderer.DrawLine(At(x1, y1), At(x2, y2), thickness * _scale, Mix(color));

    private Vector2 At(float x, float y) => _center + new Vector2(x, y) * _scale;

    private Color Mix(Color color)
    {
        // Colors are premultiplied, so a translucent color must not become opaque when tinted.
        var mixed = TintAmount <= 0f ? color : Color.Lerp(color, Tint * (color.A / 255f), TintAmount);
        return mixed * _opacity;
    }
}

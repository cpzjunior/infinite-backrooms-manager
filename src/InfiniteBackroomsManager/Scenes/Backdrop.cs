using System;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Stock;
using InfiniteBackroomsManager.Rendering;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>
/// Dim animation behind the menus: wallpaper, a lamp that fails now and then, and the whole game
/// in one line at the bottom, where the entities carry the stock away and the manager runs after them.
/// </summary>
public sealed class Backdrop
{
    private const float Speed = 80f;
    private const float Opacity = 0.6f;

    private static readonly StockItem Loot = new(1, ObjectKind.Lamp, Symptoms.Hums, Category.Humming) { Label = Category.Humming };

    private readonly int _width;
    private readonly int _height;
    private float _time;

    /// <summary>Creates the backdrop for a screen size.</summary>
    /// <param name="width">Virtual screen width.</param>
    /// <param name="height">Virtual screen height.</param>
    public Backdrop(int width, int height)
    {
        _width = width;
        _height = height;
    }

    /// <summary>Advances the animation.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds) => _time += deltaSeconds;

    /// <summary>Draws the wallpaper and the parade.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        // Wallpaper: stripes with a faint chevron between them.
        var line = renderer.Theme.Line * 0.16f;
        for (var x = 0; x < _width; x += 64)
        {
            renderer.FillRect(x, 0f, 20f, _height, line);
            for (var y = 20; y < _height; y += 64)
            {
                renderer.DrawLine(new Vector2(x + 32f, y + 8f), new Vector2(x + 42f, y), 2f, line);
                renderer.DrawLine(new Vector2(x + 42f, y), new Vector2(x + 52f, y + 8f), 2f, line);
            }
        }

        var isFailing = MathF.Sin(_time * 19f) + MathF.Sin(_time * 5.7f) + MathF.Sin(_time * 1.3f) > 2.1f;
        renderer.DrawGlow(new Vector2(640f, 40f), 520f, renderer.Theme.Accent * (isFailing ? 0.03f : 0.1f));

        var kinds = Enum.GetValues<EntityKind>();
        var floor = _height - 24f;
        var progress = _time * Speed % (_width + 420f) - 60f;
        for (var i = 0; i < kinds.Length; i++)
        {
            var at = new Vector2(progress - i * 74f, floor);
            EntityArt.Draw(renderer, kinds[i], at, _time + i * 0.4f, isStunned: false, 1f, Opacity);
        }

        ManagerArt.Draw(renderer, new Vector2(progress - kinds.Length * 74f - 60f, floor), Side.East, isWalking: true, Array.Empty<StockItem>(), _time, 1f, Opacity);
        ObjectArt.Draw(renderer, Loot, new Vector2(progress + 26f, floor), _time, 0.7f);
    }
}

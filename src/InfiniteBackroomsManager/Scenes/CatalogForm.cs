using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Audio;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Stock;
using InfiniteBackroomsManager.Input;
using InfiniteBackroomsManager.Localization;
using InfiniteBackroomsManager.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>
/// The catalog form at the desk: the object, the manual of the day and one button per category. The
/// shift goes on behind it. It only turns the player's choice into a <see cref="ManagerCommand"/>;
/// whether the choice is right is a matter for the audit.
/// </summary>
public sealed class CatalogForm
{
    private static readonly Rectangle Panel = new(230, 190, 820, 420);

    private readonly IReadOnlyList<Category> _categories;
    private int _selected;

    /// <summary>Prints the form.</summary>
    /// <param name="categories">Categories in use in the shift.</param>
    public CatalogForm(IEnumerable<Category> categories)
    {
        _categories = categories.ToArray();
    }

    /// <summary>Reads the player's choice.</summary>
    /// <param name="input">Input snapshot.</param>
    /// <param name="audio">Plays the selection sound.</param>
    /// <returns>The command to send to the shift.</returns>
    public ManagerCommand Update(InputState input, AudioService audio)
    {
        if (input.Back || input.Pressed(Keys.Q))
        {
            return ManagerCommand.None with { CloseForm = true };
        }

        for (var i = 0; i < _categories.Count; i++)
        {
            // Number keys choose at once.
            if (input.Pressed(Keys.D1 + i) || input.Pressed(Keys.NumPad1 + i))
            {
                _selected = i;
                return ManagerCommand.None with { Label = _categories[i] };
            }

            if (input.LeftClicked && ButtonBounds(i).Contains(input.MousePosition))
            {
                _selected = i;
                return ManagerCommand.None with { Label = _categories[i] };
            }
        }

        if (input.MenuLeft || input.MenuRight)
        {
            _selected = (_selected + (input.MenuRight ? 1 : -1) + _categories.Count) % _categories.Count;
            audio.Play(SoundCue.MenuMove);
        }

        return input.Confirm || input.Pressed(Keys.E)
            ? ManagerCommand.None with { Label = _categories[_selected] }
            : ManagerCommand.None;
    }

    /// <summary>Draws the form over the room.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Translations.</param>
    /// <param name="shift">The shift, for the object and the manual.</param>
    /// <param name="time">Seconds, for the animation.</param>
    public void Draw(Renderer renderer, Localizer text, WorkShift shift, float time)
    {
        if (shift.OnForm is not { } item)
        {
            return;
        }

        var paper = new Color(242, 236, 218);
        var ink = new Color(48, 42, 38);
        var font = renderer.UiFont;
        renderer.FillRect(Panel.X + 8, Panel.Y + 10, Panel.Width, Panel.Height, Color.Black * 0.45f);
        renderer.FillRect(Panel, paper);
        renderer.DrawRectOutline(new Rectangle(Panel.X + 8, Panel.Y + 8, Panel.Width - 16, Panel.Height - 16), ink, 2);
        renderer.DrawText(font, text.Get("form.title"), new Vector2(Panel.Center.X, Panel.Y + 20f), ink, TextAlign.Center, 0.7f);

        // The object, on a dark tray so that every symptom stands out.
        renderer.FillRect(270f, 250f, 230f, 200f, new Color(92, 84, 66));
        ObjectArt.Draw(renderer, item, new Vector2(385f, 330f), time, 3.4f, showLabel: false);
        renderer.DrawText(font, text.Get($"object.{item.Kind}"), new Vector2(385f, 418f), paper, TextAlign.Center, 0.6f);

        renderer.DrawText(font, text.Get("form.manual"), new Vector2(530f, 246f), new Color(170, 44, 40), TextAlign.Left, 0.55f);
        for (var i = 0; i < shift.Manual.Priority.Count; i++)
        {
            var category = shift.Manual.Priority[i];
            var y = 272f + i * 36f;
            renderer.DrawText(font, $"{i + 1}.", new Vector2(530f, y + 2f), ink, TextAlign.Left, 0.55f);
            CategoryArt.DrawTag(renderer, category, new Vector2(575f, y + 13f), 1f);
            renderer.DrawText(font, text.Get($"symptom.{category}"), new Vector2(598f, y + 2f), ink, TextAlign.Left, 0.55f);
        }

        for (var i = 0; i < _categories.Count; i++)
        {
            var bounds = ButtonBounds(i);
            var isSelected = i == _selected;
            renderer.FillRect(bounds, isSelected ? ink : new Color(222, 212, 186));
            CategoryArt.DrawTag(renderer, _categories[i], new Vector2(bounds.Center.X, bounds.Y + 26f), 1.3f);
            renderer.DrawText(font, text.Get($"category.{_categories[i]}"), new Vector2(bounds.Center.X, bounds.Y + 50f), isSelected ? paper : ink, TextAlign.Center, 0.48f);
        }

        renderer.DrawText(font, text.Get("form.hint"), new Vector2(Panel.Center.X, 566f), new Color(116, 104, 90), TextAlign.Center, 0.5f);
    }

    private Rectangle ButtonBounds(int index)
    {
        const int width = 146;
        const int gap = 8;
        var left = Panel.Center.X - (_categories.Count * (width + gap) - gap) / 2;
        return new Rectangle(left + index * (width + gap), 468, width, 84);
    }
}

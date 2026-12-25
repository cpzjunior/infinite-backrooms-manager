using System;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.UI;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>
/// The career: one row per shift with its stars, a card about the highlighted one and the reset
/// option. Locked shifts show how many stars they need.
/// </summary>
public sealed class CareerScene : Scene
{
    /// <summary>Width of a shift row.</summary>
    internal const float RowWidth = 680f;

    /// <summary>Text size of a shift row.</summary>
    internal const float RowTextScale = 0.72f;

    private const float MenuTop = 104f;
    private const float RowHeight = 44f;
    private const float ConfirmSeconds = 3f;

    private readonly IScene _back;
    private readonly Menu _menu;
    private float _resetConfirm;

    /// <summary>Builds the list.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public CareerScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        _menu = new Menu { CenterX = 380f, Top = MenuTop, Width = RowWidth, RowHeight = RowHeight, TextScale = RowTextScale, OnBack = GoBack };
        var selected = 0;
        for (var i = 0; i < ShiftCatalog.All.Count; i++)
        {
            var id = ShiftCatalog.All[i].Id;
            _menu.Add(new ButtonItem(() => Name(id), () => Services.Scenes.Switch(new ShiftIntroScene(Services, id, this)), () => Status(id), () => Services.Career.IsUnlocked(id)));
            if (Services.Career.IsUnlocked(id))
            {
                selected = i;
            }
        }

        _menu.Add(new ButtonItem(() => Text.Get(_resetConfirm > 0f ? "career.resetConfirm" : "career.reset"), Reset));
        _menu.Add(new ButtonItem(() => Text.Get("career.back"), GoBack));

        // The newest open shift is where the player most likely wants to go.
        _menu.Select(selected);
    }

    /// <summary>
    /// Key of a text with a number of stars. "1 star" is a text of its own (<c>.one</c>), because the
    /// noun changes in all five languages.
    /// </summary>
    /// <param name="key">Key of the plural text.</param>
    /// <param name="stars">How many stars.</param>
    internal static string StarsKey(string key, int stars) => stars == 1 ? key + ".one" : key;

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _resetConfirm = MathF.Max(0f, _resetConfirm - deltaSeconds);
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("career.title"), 22f);
        _menu.Draw(renderer);
        for (var i = 0; i < ShiftCatalog.All.Count; i++)
        {
            var id = ShiftCatalog.All[i].Id;
            if (Services.Career.IsUnlocked(id))
            {
                var y = MenuTop + i * RowHeight + (RowHeight - 8f) / 2f;
                ScreenDrawing.DrawStarRow(renderer, new Vector2(640f, y), Services.Career.RecordOf(id).Stars, ShiftCatalog.StarsPerShift, 10f);
            }
        }

        DrawCard(renderer);
        ScreenDrawing.DrawFooter(renderer, Text.Get("menu.hint"), 640f);
    }

    /// <summary>The right-hand card: what the highlighted shift is about, and its record.</summary>
    private void DrawCard(Renderer renderer)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        var card = new Rectangle(760, 104, 480, 510);
        var centerX = card.Center.X;
        renderer.FillRect(card, theme.Panel * 0.9f);
        renderer.DrawRectOutline(card, theme.Line, 2);
        ScreenDrawing.DrawStar(renderer, new Vector2(centerX - 60f, 142f), 16f, theme.Accent);
        renderer.DrawText(font, $"{Services.Career.TotalStars}/{ShiftCatalog.MaxStars}", new Vector2(centerX - 36f, 126f), theme.Text, TextAlign.Left, 0.9f);

        var index = _menu.SelectedIndex;
        if (index >= ShiftCatalog.All.Count)
        {
            renderer.DrawWrapped(font, Text.Get(index == ShiftCatalog.All.Count ? "career.reset.help" : "career.help"), centerX, 210f, 430f, theme.TextDim, 0.65f);
            return;
        }

        var shift = ShiftCatalog.All[index];
        renderer.DrawText(font, Name(shift.Id), new Vector2(centerX, 190f), theme.Accent, TextAlign.Center, 0.85f);
        if (!Services.Career.IsUnlocked(shift.Id))
        {
            renderer.DrawWrapped(font, Text.Format(StarsKey("career.locked.help", shift.StarsToUnlock), shift.StarsToUnlock), centerX, 250f, 430f, theme.TextDim, 0.65f);
            return;
        }

        var y = 240f + renderer.DrawWrapped(font, Text.Get($"shift.{shift.Id}.description"), centerX, 240f, 430f, theme.Text, 0.65f) + 24f;
        foreach (var line in ShiftIntroScene.Goals(Text, shift.Rules))
        {
            ScreenDrawing.DrawStar(renderer, new Vector2(796f, y + 11f), 9f, theme.Accent);
            renderer.DrawText(font, line, new Vector2(814f, y), theme.Text, TextAlign.Left, 0.55f);
            y += 30f;
        }

        var record = Services.Career.RecordOf(shift.Id);
        if (record.Attempts > 0)
        {
            renderer.DrawText(font, Text.Format("career.best", record.BestPoints), new Vector2(centerX, y + 20f), theme.TextDim, TextAlign.Center, 0.6f);
        }
    }

    private string Name(ShiftId id) => $"{(int)id + 1}. {Text.Get($"shift.{id}")}";

    private string? Status(ShiftId id)
    {
        var needed = ShiftCatalog.Get(id).StarsToUnlock;
        return Services.Career.IsUnlocked(id) ? null : Text.Format(StarsKey("career.needs", needed), needed);
    }

    /// <summary>The first press asks for confirmation; the second, within a few seconds, erases the career.</summary>
    private void Reset()
    {
        if (_resetConfirm <= 0f)
        {
            _resetConfirm = ConfirmSeconds;
            return;
        }

        Services.ResetCareer();
        Services.Scenes.Switch(new CareerScene(Services, _back));
    }

    private void GoBack() => Services.Scenes.Switch(_back);
}

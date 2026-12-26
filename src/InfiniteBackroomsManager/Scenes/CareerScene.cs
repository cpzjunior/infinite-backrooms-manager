using System;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.UI;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>The eight shifts, their stars and a card that tells what waits in the highlighted one.</summary>
public sealed class CareerScene : Scene
{
    /// <summary>Width of a row of the list.</summary>
    internal const float RowWidth = 680f;

    /// <summary>Text size of a row of the list.</summary>
    internal const float RowTextScale = 0.72f;

    /// <summary>Widest line of the card.</summary>
    internal const float CardTextWidth = 430f;

    /// <summary>With a finger, the list and the card leave both sides to the buttons.</summary>
    internal const float TouchRowWidth = 440f;

    /// <summary>Text size of a row of the narrow list.</summary>
    internal const float TouchRowTextScale = 0.66f;

    /// <summary>Widest line of the narrow card.</summary>
    internal const float TouchCardTextWidth = 370f;

    /// <summary>Text size of the title of the narrow card.</summary>
    internal const float TouchCardTitleScale = 0.74f;

    private const float MenuTop = 104f;
    private const float RowHeight = 50f;
    private const float ConfirmSeconds = 3f;

    private static readonly Color BossColor = new(255, 110, 96);

    private readonly IScene _back;
    private readonly Menu _menu;
    private readonly bool _isNarrow;
    private float _resetConfirm;

    /// <summary>Builds the list from the catalog.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public CareerScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        _isNarrow = services.Input.UsingTouch;
        _menu = new Menu
        {
            CenterX = _isNarrow ? TouchLayout.RowsStart + TouchRowWidth / 2f : 380f,
            Top = MenuTop,
            Width = _isNarrow ? TouchRowWidth : RowWidth,
            RowHeight = RowHeight,
            TextScale = _isNarrow ? TouchRowTextScale : RowTextScale,
            OnBack = GoBack,
        };
        var selected = 0;
        for (var i = 0; i < ShiftCatalog.All.Count; i++)
        {
            var id = ShiftCatalog.All[i].Id;
            _menu.Add(new ButtonItem(() => Name(id), () => Start(id), enabled: () => Services.Career.IsUnlocked(id)));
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
                var stars = Services.Career.RecordOf(id).Stars;
                if (_isNarrow)
                {
                    // Small ones: the longest name almost reaches them.
                    ScreenDrawing.DrawStarRow(renderer, new Vector2(TouchLayout.RowsStart + TouchRowWidth - 42f, y), stars, ShiftCatalog.StarsPerShift, 6f, 15f);
                }
                else
                {
                    ScreenDrawing.DrawStarRow(renderer, new Vector2(640f, y), stars, ShiftCatalog.StarsPerShift, 10f);
                }
            }
        }

        DrawCard(renderer);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"), 640f);
    }

    /// <summary>The right-hand card: the minigames of the highlighted shift, with the bosses in red.</summary>
    private void DrawCard(Renderer renderer)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        var card = _isNarrow ? new Rectangle(664, 104, 406, 510) : new Rectangle(760, 104, 480, 510);
        var textWidth = _isNarrow ? TouchCardTextWidth : CardTextWidth;
        var centerX = card.Center.X;
        renderer.FillRect(card, theme.Panel * 0.9f);
        renderer.DrawRectOutline(card, theme.Line, 2);
        ScreenDrawing.DrawStar(renderer, new Vector2(centerX - 60f, 142f), 16f, theme.Accent);
        renderer.DrawText(font, $"{Services.Career.TotalStars}/{ShiftCatalog.MaxStars}", new Vector2(centerX - 36f, 126f), theme.Text, TextAlign.Left, 0.9f);

        var index = _menu.SelectedIndex;
        if (index >= ShiftCatalog.All.Count)
        {
            renderer.DrawWrapped(font, Text.Get(index == ShiftCatalog.All.Count ? "career.reset.help" : "career.help"), centerX, 210f, textWidth, theme.TextDim, 0.65f);
            return;
        }

        var shift = ShiftCatalog.All[index];
        renderer.DrawText(font, Name(shift.Id), new Vector2(centerX, 190f), theme.Accent, TextAlign.Center, _isNarrow ? TouchCardTitleScale : 0.85f);
        if (!Services.Career.IsUnlocked(shift.Id))
        {
            renderer.DrawWrapped(font, Text.Get("career.locked"), centerX, 250f, textWidth, theme.TextDim, 0.65f);
            return;
        }

        var y = 240f + renderer.DrawWrapped(font, Text.Get($"shift.{shift.Id}.help"), centerX, 240f, textWidth, theme.Text, 0.65f) + 24f;
        foreach (var round in shift.Plan.Rounds)
        {
            var isBoss = Minigames.IsBoss(round.Id);
            renderer.DrawText(font, Text.Get($"mini.{round.Id}"), new Vector2(centerX, y), isBoss ? BossColor : theme.Accent, TextAlign.Center, 0.65f);
            y += 32f;
        }

        renderer.DrawWrapped(font, Text.Get("career.stars"), centerX, 540f, textWidth, theme.TextDim, 0.55f);
    }

    private string Name(ShiftId id) => $"{(int)id + 1}. {Text.Get($"shift.{id}")}";

    private void Start(ShiftId id) => Services.Scenes.Switch(new MinigameScene(Services, new MinigameSetup(ShiftCatalog.Get(id).Plan, this, Shift: id)));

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

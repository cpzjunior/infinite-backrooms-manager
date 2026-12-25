using System;
using System.Collections.Generic;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Input;
using InfiniteBackroomsManager.Localization;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.UI;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>The memo before a shift: what management says, what is new and what the stars ask for.</summary>
public sealed class ShiftIntroScene : Scene
{
    /// <summary>Width of the lines of the memo and of the help.</summary>
    internal const float TextWidth = 900f;

    /// <summary>Text size of the memo.</summary>
    internal const float MemoScale = 0.68f;

    /// <summary>Text size of the help.</summary>
    internal const float HelpScale = 0.62f;

    /// <summary>Most lines of the memo: the help starts right below.</summary>
    internal const int MemoLines = 4;

    /// <summary>Most lines of the help: the goals start right below.</summary>
    internal const int HelpLines = 6;

    private const float LettersPerSecond = 80f;

    private readonly ShiftDefinition _shift;
    private readonly IScene _back;
    private readonly Menu _menu;
    private float _letters;

    /// <summary>Prepares the memo.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="shift">Shift about to start.</param>
    /// <param name="back">Scene to go back to.</param>
    public ShiftIntroScene(GameServices services, ShiftId shift, IScene back)
        : base(services)
    {
        _shift = ShiftCatalog.Get(shift);
        _back = back;
        _menu = new Menu { Top = 556f, RowHeight = 42f, TextScale = 0.85f, OnBack = GoBack }
            .Add(new ButtonItem(() => Text.Get("intro.start"), Start))
            .Add(new ButtonItem(() => Text.Get("intro.back"), GoBack));

        // Played before: no need to wait for the typewriter again.
        _letters = services.Career.RecordOf(shift).Attempts > 0 ? float.MaxValue : 0f;
    }

    /// <summary>What each star asks for, already translated.</summary>
    /// <param name="text">Translations.</param>
    /// <param name="rules">Rules of the shift.</param>
    public static IReadOnlyList<string> Goals(Localizer text, ShiftRules rules) => new[]
    {
        text.Format("goal.orders", rules.OrdersRequired),
        text.Format("goal.stock", rules.StockTarget),
        text.Get("goal.clean"),
    };

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        var length = Memo.Length;
        if (_letters < length)
        {
            // The first press finishes the text; the next ones go to the menu.
            _letters = Input.Confirm || Input.LeftClicked ? length : _letters + deltaSeconds * LettersPerSecond;
            return;
        }

        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        var ink = new Color(48, 42, 38);

        renderer.DrawText(font, Text.Format("intro.shift", (int)_shift.Id + 1), new Vector2(640f, 14f), theme.TextDim, TextAlign.Center, 0.7f);
        ScreenDrawing.DrawTitle(renderer, Text.Get($"shift.{_shift.Id}"), 36f);

        renderer.FillRect(168f, 112f, 960f, 158f, Color.Black * 0.35f);
        renderer.FillRect(160f, 104f, 960f, 158f, new Color(242, 236, 218));
        renderer.DrawText(font, Text.Get("intro.memo"), new Vector2(640f, 112f), new Color(170, 44, 40), TextAlign.Center, 0.55f);
        var shown = Memo[..(int)Math.Clamp(_letters, 0f, Memo.Length)];
        renderer.DrawWrapped(font, shown, 640f, 142f, TextWidth, ink, MemoScale);
        if (_letters < Memo.Length)
        {
            return;
        }

        renderer.FillRect(160f, 276f, 960f, 156f, theme.Panel * 0.9f);
        renderer.DrawWrapped(font, Text.Get($"shift.{_shift.Id}.help"), 640f, 284f, TextWidth, theme.Text, HelpScale);
        var y = 444f;
        foreach (var goal in Goals(Text, _shift.Rules))
        {
            var width = renderer.MeasureWidth(font, goal, 0.62f);
            ScreenDrawing.DrawStar(renderer, new Vector2(620f - width / 2f, y + 12f), 11f, theme.Accent);
            renderer.DrawText(font, goal, new Vector2(650f, y), theme.Accent, TextAlign.Center, 0.62f);
            y += 32f;
        }

        _menu.Draw(renderer);
        renderer.DrawText(font, Text.Get(ControlSchemes.HelpKey(Services.Settings.Control)), new Vector2(640f, 644f), theme.TextDim, TextAlign.Center, 0.58f);
    }

    private string Memo => Text.Get($"intro.{_shift.Id}");

    private void Start() =>
        Services.Scenes.Switch(new ShiftScene(Services, new ShiftSetup(_shift.Id, _shift.Rules, GameServices.NewSeed(), _back)));

    private void GoBack() => Services.Scenes.Switch(_back);
}

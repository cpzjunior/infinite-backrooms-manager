using System;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.Settings;
using InfiniteBackroomsManager.UI;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>
/// Quick shift: the player writes the rules. The choices are remembered between sessions, and the
/// result gives no stars, so the career keeps its meaning.
/// </summary>
public sealed class QuickShiftScene : Scene
{
    private static readonly bool[] OnOff = { false, true };

    private static readonly string[] HelpKeys =
    {
        "quick.minutes.help", "quick.categories.help", "quick.range.help", "quick.visitors.help",
        "quick.tricky.help", "quick.phenomena.help", "quick.start.help", "quick.back.help",
    };

    private readonly IScene _back;
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public QuickShiftScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        var quick = services.Settings.QuickShift;
        _menu = new Menu { Top = 130f, Width = 960f, RowHeight = 54f, TextScale = 0.85f, OnBack = GoBack }
            .Add(new SliderItem(() => Text.Get("quick.minutes"), () => quick.Minutes, value => Change(() => quick.Minutes = value), 1, QuickShiftSettings.MinMinutes, QuickShiftSettings.MaxMinutes, Number))
            .Add(new SliderItem(() => Text.Get("quick.categories"), () => quick.Categories, value => Change(() => quick.Categories = value), 1, QuickShiftSettings.MinCategories, QuickShiftSettings.MaxCategories, Number))
            .Add(new SliderItem(() => Text.Get("quick.range"), () => quick.Range, value => Change(() => quick.Range = value), 1, 1, QuickShiftSettings.MaxRange, Number))
            .Add(new ChoiceItem<VisitorLevel>(() => Text.Get("quick.visitors"), Enum.GetValues<VisitorLevel>(), () => quick.Visitors, value => Change(() => quick.Visitors = value), level => Text.Get($"visitors.{level}")))
            .Add(new ChoiceItem<bool>(() => Text.Get("quick.tricky"), OnOff, () => quick.TrickyObjects, value => Change(() => quick.TrickyObjects = value), OnOffText))
            .Add(new ChoiceItem<bool>(() => Text.Get("quick.phenomena"), OnOff, () => quick.Phenomena, value => Change(() => quick.Phenomena = value), OnOffText))
            .Add(new ButtonItem(() => Text.Get("quick.start"), Start))
            .Add(new ButtonItem(() => Text.Get("quick.back"), GoBack));
        _menu.Select(HelpKeys.Length - 2);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("quick.title"), 36f);
        _menu.Draw(renderer);
        renderer.DrawWrapped(renderer.UiFont, Text.Get(HelpKeys[_menu.SelectedIndex]), 640f, 574f, 1000f, renderer.Theme.TextDim, 0.65f);
        ScreenDrawing.DrawFooter(renderer, Text.Get("menu.hint"), 640f);
    }

    private string Number(int value) => value.ToString(Text.Culture);

    private string OnOffText(bool value) => Text.Get(value ? "options.on" : "options.off");

    /// <summary>Applies a change and saves it, so the choices survive a restart.</summary>
    private void Change(Action change)
    {
        change();
        Services.SaveSettings();
    }

    private void Start() =>
        Services.Scenes.Switch(new ShiftScene(Services, new ShiftSetup(null, Services.Settings.QuickShift.ToRules(), GameServices.NewSeed(), this)));

    private void GoBack() => Services.Scenes.Switch(_back);
}

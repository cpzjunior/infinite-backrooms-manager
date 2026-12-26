using System;
using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.Settings;
using InfiniteBackroomsManager.UI;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>A shift by the player's own rules: one minigame or a draw, how hard, and with or without a boss.</summary>
public sealed class QuickShiftScene : Scene
{
    private static readonly bool[] OnOff = { false, true };

    /// <summary>Null first: the draw.</summary>
    private static readonly IReadOnlyList<MinigameId?> Choices = Enum.GetValues<MinigameId>().Select(id => (MinigameId?)id).Prepend(null).ToArray();

    private readonly IScene _back;
    private readonly MinigameDeck _deck = new(GameServices.NewSeed());
    private readonly Menu _menu;

    /// <summary>Builds the form from the saved choices.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public QuickShiftScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        var quick = services.Settings.QuickShift;
        _menu = new Menu { Top = 150f, Width = services.Input.UsingTouch ? TouchLayout.MenuRoom : 960f, RowHeight = 60f, TextScale = 0.85f, OnBack = GoBack }
            .Add(new ChoiceItem<MinigameId?>(() => Text.Get("quick.minigame"), Choices, () => quick.Minigame, value => Change(() => quick.Minigame = value), MinigameName))
            .Add(new SliderItem(() => Text.Get("quick.count"), () => quick.Count, value => Change(() => quick.Count = value), 1, 1, QuickShiftSettings.MaxCount, value => quick.Minigame is null ? value.ToString(Text.Culture) : "-"))
            .Add(new ChoiceItem<bool>(() => Text.Get("quick.level"), OnOff, () => quick.IsHard, value => Change(() => quick.IsHard = value), isHard => Text.Get(isHard ? "quick.level.hard" : "quick.level.normal")))
            .Add(new ChoiceItem<bool>(() => Text.Get("quick.boss"), OnOff, () => quick.HasBoss, value => Change(() => quick.HasBoss = value), value => Text.Get(value ? "options.on" : "options.off")))
            .Add(new ButtonItem(() => Text.Get("quick.start"), Start))
            .Add(new ButtonItem(() => Text.Get("quick.back"), GoBack));
        _menu.Select(4);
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
        renderer.DrawWrapped(renderer.UiFont, Help(), 640f, 540f, 1000f, renderer.Theme.TextDim, 0.65f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"), 640f);
    }

    private string Help() => _menu.SelectedIndex switch
    {
        0 when Services.Settings.QuickShift.Minigame is { } id => Text.Get($"mini.{id}.help"),
        0 => Text.Get("quick.draw.help"),
        1 => Text.Get("quick.count.help"),
        3 => Text.Get("quick.boss.help"),
        _ => Text.Get("quick.start.help"),
    };

    private string MinigameName(MinigameId? id) => Text.Get(id is { } chosen ? $"mini.{chosen}" : "quick.draw");

    private void Change(Action change)
    {
        change();
        Services.SaveSettings();
    }

    private void Start() =>
        Services.Scenes.Switch(new MinigameScene(Services, new MinigameSetup(Services.Settings.QuickShift.ToPlan(_deck), this, _deck)));

    private void GoBack() => Services.Scenes.Switch(_back);
}

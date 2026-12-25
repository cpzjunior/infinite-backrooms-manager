using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.UI;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>Title screen: career, quick shift, options and quit.</summary>
public sealed class MainMenuScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public MainMenuScene(GameServices services)
        : base(services)
    {
        _menu = new Menu { Top = 350f }
            .Add(new ButtonItem(() => Text.Get("menu.career"), () => Services.Scenes.Switch(new CareerScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.quickShift"), () => Services.Scenes.Switch(new QuickShiftScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.quit"), Services.Quit));
    }

    /// <summary>Draws the title in two lines: it is too long for one.</summary>
    /// <param name="renderer">Where to draw.</param>
    public static void DrawLogo(Renderer renderer)
    {
        renderer.DrawText(renderer.TitleFont, GameInfo.TitleTop, new Vector2(640f, 84f), renderer.Theme.Accent, TextAlign.Center);
        renderer.DrawText(renderer.TitleFont, GameInfo.TitleBottom, new Vector2(640f, 160f), renderer.Theme.Text, TextAlign.Center, 0.8f);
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
        DrawLogo(renderer);
        renderer.DrawText(renderer.UiFont, Text.Get("menu.subtitle"), new Vector2(640f, 250f), renderer.Theme.TextDim, TextAlign.Center, 0.85f);
        _menu.Draw(renderer);

        ScreenDrawing.DrawStar(renderer, new Vector2(40f, 40f), 14f, renderer.Theme.Accent);
        renderer.DrawText(renderer.UiFont, $"{Services.Career.TotalStars}/{ShiftCatalog.MaxStars}", new Vector2(62f, 26f), renderer.Theme.Text, TextAlign.Left, 0.8f);
        ScreenDrawing.DrawFooter(renderer, Text.Get("menu.hint"), 620f);
        renderer.DrawText(renderer.UiFont, GameInfo.Version, new Vector2(1260f, 24f), renderer.Theme.TextDim * 0.7f, TextAlign.Right, 0.55f);
    }
}

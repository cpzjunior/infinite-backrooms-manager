using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using InfiniteBackroomsManager.Localization;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.UI;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>First-run screen. Shown only while no language has been saved.</summary>
public sealed class LanguageSelectScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds one button per language and preselects the operating system's language.</summary>
    /// <param name="services">Shared game services.</param>
    public LanguageSelectScene(GameServices services)
        : base(services)
    {
        _menu = new Menu { Top = 300f, Width = 520f, RowHeight = 56f };

        foreach (var language in LanguageCatalog.All)
        {
            _menu.Add(new ButtonItem(() => language.NativeName, () => Choose(language)));
        }

        var guess = LanguageCatalog.FromCulture(CultureInfo.CurrentUICulture);
        _menu.Select(LanguageCatalog.All.ToList().IndexOf(guess));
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
        MainMenuScene.DrawLogo(renderer);

        // The prompt follows the highlighted language: the player has not chosen one yet.
        var highlighted = LanguageCatalog.All[_menu.SelectedIndex];
        renderer.DrawText(renderer.UiFont, Text.GetIn(highlighted.Code, "language.choose"), new Vector2(640f, 246f), renderer.Theme.TextDim, TextAlign.Center);

        _menu.Draw(renderer);
    }

    /// <summary>Saves the language and goes to the main menu.</summary>
    private void Choose(Language language)
    {
        Services.SetLanguage(language.Code);
        Services.Scenes.Switch(new MainMenuScene(Services));
    }
}

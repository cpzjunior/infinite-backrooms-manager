| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. Receitas

Guias passo a passo para as mudanças mais comuns, com os arquivos que cada uma toca.

## Adicionar uma tela (cena)

1. Crie `Scenes/MyScene.cs`, derivando de `Scene`.
2. Monte um `Menu` no construtor e receba a cena para onde voltar.
3. Implemente `Update` e `Draw`.
4. Abra: `Services.Scenes.Switch(new MyScene(Services, this));`

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

## Adicionar um texto traduzido

1. Adicione uma linha à tabela em `scripts/generate-texts.cs`:
   `("my.key", "English", "Português", "Español", "Italiano", "Deutsch"),`.
2. Rode `dotnet run scripts/generate-texts.cs` na raiz do repositório.
3. Use `Text.Get("my.key")`, ou `Text.Format("my.key", value)` para marcadores `{0}`.
4. Rode `dotnet test`: ele acha chaves ausentes, marcadores diferentes, caracteres fora do Latin-1 e
   textos longos demais para o painel.

## Adicionar um idioma

1. Adicione uma coluna à tabela e o código em `codes`, em `scripts/generate-texts.cs`.
2. Registre em `Localization/LanguageCatalog.cs`.
3. Para caracteres além do Latin-1, adicione uma `CharacterRegion` aos `.spritefont` e use uma fonte que
   os tenha.

## Adicionar uma opção

1. Adicione a propriedade em `Settings/GameSettings.cs` e corrija valores inválidos em `Sanitize`.
2. Adicione em `Scenes/GameServices.cs` um método que muda, aplica e salva.
3. Adicione uma linha em `Scenes/OptionsScene.cs` e o texto dela.

## Adicionar um turno

1. Adicione um valor a `ShiftId` e uma `ShiftDefinition` ao `ShiftCatalog`: estrelas para abrir e só as
   regras diferentes do padrão.
2. Adicione os textos `shift.{Id}`, `shift.{Id}.description`, `shift.{Id}.help`, `intro.{Id}` e
   `outro.{Id}`.
3. Rode os testes e a [simulação](#ajustar-a-dificuldade).

```csharp
new ShiftDefinition(ShiftId.NightShift, 17, ShiftRules.Default with
{
    CategoryCount = 4,
    Entities = new[] { EntityKind.Gnawer },
    BlackoutIntervalSeconds = 20f,
}),
```

A tela de carreira comporta dez linhas; a décima primeira exige um `RowHeight` menor em `CareerScene`.

## Mudar o almoxarifado

Edite o mapa em texto de `Core/Halls/StoreroomPlan.cs`. `K` é a mesa, `C` o balcão e `0` a `4` as
prateleiras, na ordem de `Category`. Cada caractere precisa formar um retângulo, com uma célula livre à
frente; os testes conferem.

```text
"#...111111............222222...#",
"#...111111............222222...#",
"#..............................#",
"#..............................#",
"................................",
".........KKK........CCC.........",
```

## Adicionar uma categoria

1. Adicione um valor a `Category`, uma flag a `Symptoms` e uma linha a `Manual.SymptomOf`.
2. Desenhe a prateleira dela em `StoreroomPlan` com o próximo dígito.
3. Dê cor e ícone em `Rendering/CategoryArt.cs` e anime o sintoma em `Rendering/ObjectArt.cs`.
4. Adicione os textos `category.{Nome}` e `symptom.{Nome}`.
5. Aumente `CategoryCount` nos turnos que a usam e `QuickShiftSettings.MaxCategories`. A ficha comporta
   cinco botões; estreite-os em `CatalogForm`.

## Adicionar um objeto

Adicione um valor a `ObjectKind`, desenhe em `ObjectArt.DrawKind` e crie o texto `object.{Nome}`.

## Adicionar uma entidade

1. Adicione um valor a `EntityKind` e um perfil ao `EntityCatalog`.
2. Descreva a ação dela em `EntityCrew.Work`. Andar, sair e levar carimbo já funcionam.
3. Desenhe em `EntityArt` e crie o texto `entity.{Nome}`.
4. Liste-a em `Entities` nos turnos que ela deve visitar.

## Ajustar a dificuldade

Um turno é C# puro, então três bots podem jogar centenas deles:

```csharp
var rules = ShiftCatalog.Get(ShiftId.LunchBreak).Rules;
var report = BalanceSimulator.Measure(rules, BotProfile.Medium, runs: 200);
Console.WriteLine($"{report.PassRate:P0} passed, {report.AverageStars:F2} stars");
```

Rode em um teste ou em um pequeno projeto de console que referencie o jogo. Os botões de ajuste, do mais
suave ao mais forte: `StockTarget`, `EntityIntervalSeconds`, `ItemRange`, `OrdersRequired`. Atualize a
tabela do [capítulo 4](../04-shifts-and-balance/README.pt-BR.md#balanceamento-por-simulação).

## Adicionar um efeito sonoro

1. Adicione um valor a `SoundCue` e a receita dele no construtor de `AudioService`.
2. Toque, em geral num tratador de evento de `ShiftScene`: `Services.Audio.Play(SoundCue.MyCue);`

## Mudar a música

`Audio/Music/MenuTheme.cs` é a partitura. Mude as notas, rode o jogo e ouça. `MusicTests` protege as
regras de conforto ([capítulo 5](../05-audio/README.pt-BR.md)).

## Mudar o ícone

Edite as formas em `scripts/make-icon.cs` e rode `dotnet run scripts/make-icon.cs`. Ele reescreve
`Icon.ico` e `Icon.bmp`.

## Capturar telas e vídeo

Os dois funcionam em builds Debug e Release, sempre em 1280x720 e sem barras pretas.

- **F2** salva um PNG em `Imagens/Infinite Backrooms Manager/`.
- **F3** inicia e para um MP4 (H.264, 60 fps) em `Vídeos/Infinite Backrooms Manager/`. Um ponto vermelho
  pisca na janela, não no vídeo.

Onde essas pastas não existem, é usada a pasta pessoal. Uma mensagem curta confirma cada captura ou
explica a falha.

A gravação precisa do [ffmpeg](https://ffmpeg.org) no `PATH` (no Windows: `winget install Gyan.FFmpeg`,
depois reabra o terminal ou a IDE).

- **O vídeo é mudo:** o MonoGame não expõe o áudio mixado. Use o [OBS Studio](https://obsproject.com)
  para um trailer com som.
- O gravador escreve um quadro de vídeo por quadro desenhado. Em uma máquina que não mantém 60 quadros
  por segundo ao gravar, o vídeo fica mais rápido que o jogo.
- Pare com F3 ou feche a janela. O botão Stop do depurador mata o jogo e pode deixar um arquivo
  corrompido.

Como funciona (`Rendering/FrameCapture.cs`): depois de `Renderer.EndFrame`, o quadro ainda está em um
`RenderTarget2D`. A captura o salva como PNG; o gravador copia os pixels para a entrada padrão de um
processo `ffmpeg`.

## Publicar uma versão

1. Mude a versão em `<Version>` (`InfiniteBackroomsManager.csproj`) e em `GameInfo.Version`.
2. Rode `./scripts/publish.ps1` (PowerShell 7). Ele roda os testes, gera um pacote autocontido por
   sistema e mostra o SHA-256 de cada zip em `artifacts/release/<versão>/`.
3. Crie a tag no GitHub e anexe os zips.

Os sistemas padrão são `win-x64` e `linux-x64`; escolha outros com `-Runtimes win-x64, osx-arm64`. Builds
Release não têm teclas de debug. Zips feitos no Windows perdem a permissão de execução do Unix:
jogadores de Linux rodam `chmod +x InfiniteBackroomsManager` uma vez.

Anterior: [2. Corredores e entidades](../02-corridors-and-entities/README.pt-BR.md) · Próximo: [4. Turnos, estrelas e balanceamento](../04-shifts-and-balance/README.pt-BR.md)

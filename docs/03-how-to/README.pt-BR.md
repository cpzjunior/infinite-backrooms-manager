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

## Adicionar um minijogo

1. Adicione um valor a `MinigameId`, antes dos chefões, e uma linha em `Minigames.Create`.
2. Crie a subclasse de `Minigame` em `Core/Shifts`. Ela só preenche quatro passos:
   `Constrain`, `Stamp`, `Advance` e `OutcomeAtTheEnd`.
3. Desenhe em `MinigameArt` e adicione o caso em `Draw`.
4. Adicione os textos `mini.<Id>`, `.help`, `.won` e `.lost`.
5. Coloque-o em um expediente do `ShiftCatalog`. O Turno rápido o encontra sozinho.
6. Rode os testes. `Standing_still_never_wins` já vale para o minijogo novo.

Boas perguntas antes de começar: dá para explicar em uma frase? Usa só andar e carimbar? O jogador entende por que
perdeu?

## Adicionar um chefão

Faça o mesmo, inclua-o em `Minigames.Bosses` e ajuste `Minigames.OtherBoss`, que hoje alterna entre dois.

## Adicionar um expediente

1. Adicione um valor a `ShiftId` e uma linha ao `ShiftCatalog`: os minijogos e, no fim, o chefão.
2. Adicione os textos `shift.{Id}` e `shift.{Id}.help`.

```csharp
Shift(ShiftId.NightShift, (MinigameId.Blackout, 1), (MinigameId.Maze, 1), (MinigameId.Demon, 1)),
```

O número é a dificuldade: 0 ou 1. Um minijogo que aparece pela primeira vez deve usar 0; um teste confere. A tela de
carreira comporta oito linhas; a nona exige um `RowHeight` menor em `CareerScene`.

## Adicionar um objeto

Adicione um valor a `ObjectKind` e desenhe em `ObjectArt.DrawKind`. O Impostor passa a usá-lo.

## Ajustar a dificuldade

Um minijogo é C# puro, então um robô pode jogar centenas deles em um pequeno projeto de console:

```csharp
var game = Minigames.Create(MinigameId.Fire, level: 1, new EventBus(), seed: 7);
while (game.Outcome == MinigameOutcome.Playing)
{
    game.Update(1f / 60f, MyBot(game));
}
```

Atualize a tabela do [capítulo 4](../04-shifts-and-balance/README.pt-BR.md#dificuldade-medida-por-robôs).

## Adicionar um efeito sonoro

1. Adicione um valor a `SoundCue` e a receita dele no construtor de `AudioService`.
2. Toque, em geral em `MinigameScene.React`: `Services.Audio.Play(SoundCue.MyCue);`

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

## Gerar as versões de navegador e Android

As duas compilam os mesmos arquivos do jogo de desktop; cada projeto só acrescenta um ponto de
entrada e uma classe de plataforma. Elas não estão na solution, porque precisam de ferramentas
extras e o jogo de desktop não.

### Navegador

**Usa:** o projeto `src/InfiniteBackroomsManager.Web`, o .NET compilado para WebAssembly e uma prévia do
MonoGame, a primeira com suporte à web.

**Instale**, só uma vez (o `dotnet-serve` é um pequeno servidor web para testar):

```bash
dotnet workload restore src/InfiniteBackroomsManager.Web/InfiniteBackroomsManager.Web.csproj
dotnet tool install -g dotnet-serve
```

**Gere e teste:**

```bash
dotnet publish src/InfiniteBackroomsManager.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abra `http://localhost:8080`. Abrir o `index.html` direto do disco não funciona. Para publicar,
envie o conteúdo de `artifacts/web/wwwroot` para o itch.io ou o GitHub Pages como está. Os saves
ficam no navegador do jogador.

### Android

**Usa:** o projeto `src/InfiniteBackroomsManager.Android`, o MonoGame estável, o Android SDK e um JDK. O Visual
Studio não é necessário.

**Instale**, só uma vez. O segundo comando baixa o Android SDK e o JDK para `C:\android` e aceita
as licenças do Android; os dois últimos dizem ao build onde eles estão. No Linux e no macOS, troque
as pastas e defina as duas variáveis no seu shell.

```powershell
dotnet workload install android
dotnet build src/InfiniteBackroomsManager.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Depois, abra um novo terminal. Se você usa o Visual Studio, a carga de trabalho "Desenvolvimento de
interface do usuário de aplicativo multiplataforma do .NET" substitui este passo.

**Gere e teste**, com um celular conectado (depuração USB ligada) ou um emulador aberto:

```bash
dotnet build src/InfiniteBackroomsManager.Android -t:Run
```

Para ter um `.apk` e copiar para o celular, use `./scripts/publish.ps1 -Android`
([Publicar uma versão](#publicar-uma-versão)).

Para atender outro sistema, implemente `Platform/IGamePlatform.cs` em um projeto como esses.

## Publicar uma versão

`scripts/publish.ps1` gera os pacotes que os jogadores baixam. Ele roda no PowerShell 7.4+
(Windows, Linux ou macOS):

1. Mude a versão em **dois** lugares: `<Version>` no `InfiniteBackroomsManager.csproj` e
   `GameInfo.Version` (mostrada no menu). O script para se os dois não baterem.
2. Rode `./scripts/publish.ps1` na raiz do repositório. Ele roda os testes, publica um build
   Release autocontido por sistema (o jogador não precisa do .NET) e empacota cada um em
   `artifacts/release/<versão>/`.
3. Crie a tag `v<versão>` (por exemplo `v1.1.0`) no GitHub e anexe os pacotes na release.

O padrão são todos os sistemas desktop que o MonoGame suporta: Windows, Linux e macOS, cada um
em x64 e ARM64. Escolha menos com `-Runtimes win-x64, linux-x64`. Builds Release não têm as
teclas de debug (F9/F10). Os pacotes de Windows são `.zip`; os de Linux e macOS são `.tar.gz`,
que guarda a permissão de executar o jogo. O build de macOS não é notarizado pela Apple, então
na primeira abertura o jogador precisa autorizá-lo nos ajustes de privacidade e segurança do
sistema.

O script vem da skill e encontra sozinho o projeto, o nome e a versão. `-Web` acrescenta a
versão de navegador em `.zip` e `-Android` acrescenta um `.apk`, assinado com a chave de debug
do computador que o gera: o celular só atualiza o jogo se o `.apk` novo tiver a mesma chave.

Anterior: [2. Como os minijogos funcionam](../02-corridors-and-entities/README.pt-BR.md) · Próximo: [4. Expedientes, estrelas e dificuldade](../04-shifts-and-balance/README.pt-BR.md)

| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Infinite Backrooms Manager: Entity-Proof Audit

Um jogo de minijogos absurdos ambientado nas Backrooms. Você é o gerente de um prédio aparentemente infinito e
tem um carimbo. Proteja uma caneca viva, fuja da escuridão, atenda o telefone sem dentes, apague um incêndio que
tem opinião e tente sobreviver ao expediente.

Este é um **jogo didático**, feito com MonoGame (C#/.NET) e a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por que ele
foi feito assim.

<img src="docs/media/images/menu.png" alt="Menu do jogo: Career, Quick shift, Options e Quit" width="640">

## Veja o jogo

Clique em uma animação para abrir o vídeo completo. Os vídeos não têm som.

| Invasão (42 s) | Corredor (28 s) | Chefão: Copiadora (20 s) |
|---|---|---|
| <a href="docs/media/videos/video-20261225-110447.mp4"><img src="docs/media/images/invasion.gif" alt="Vídeo: O gerente carimba uma criatura enquanto a caneca espera" width="270"></a> | <a href="docs/media/videos/video-20261225-110643.mp4"><img src="docs/media/images/hallway.gif" alt="Vídeo: O gerente corre para a saída verde com a escuridão logo atrás" width="270"></a> | <a href="docs/media/videos/video-20261225-110531.mp4"><img src="docs/media/images/boss-copier.gif" alt="Vídeo: A copiadora verdadeira explode em papel depois do carimbo" width="270"></a> |

## Recursos

- **Dez minijogos e dois chefões**, cada um explicado em uma frase. Só há dois comandos: andar e carimbar.
- **Expedientes curtos:** de 1 a 3 minijogos e um chefão. Três advertências e você é demitido.
- **Dois chefões que se alternam:** uma copiadora que copia a si mesma e um demônio que queima quem ele vê andar.
- **Carreira de oito expedientes**, com até três estrelas em cada um.
- **Turno rápido:** escolha um minijogo ou deixe sortear, na dificuldade que quiser.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch), três volumes,
  tela cheia, 4 temas de cores e uma chave para os efeitos de movimento.
- **Sem arquivos de arte ou som:** a arte usa formas primitivas; efeitos e música do menu são
  sintetizados em código.

## Requisitos

O jogo de desktop só precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download). As outras
versões são opcionais:

| Versão | Projeto | MonoGame | O que instalar além do .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/InfiniteBackroomsManager` | DesktopGL 3.8.6.1 | Nada |
| Navegador | `src/InfiniteBackroomsManager.Web` | WebGL2 3.8.7-preview.1 (uma prévia) | Workload `wasm-tools` |
| Android 9 ou mais novo | `src/InfiniteBackroomsManager.Android` | Android 3.8.6.1 | Workload `android`, Android SDK e um JDK |

Os comandos estão em [Gerar as versões de navegador e Android](docs/03-how-to/README.pt-BR.md#gerar-as-versões-de-navegador-e-android).

## Executar

```bash
dotnet run --project src/InfiniteBackroomsManager
dotnet test
```

O primeiro build restaura as ferramentas de conteúdo do MonoGame (`.config/dotnet-tools.json`) e
compila as fontes.

## Como jogar

| | Teclado | Controle | Toque |
|---|---|---|---|
| Andar | Setas ou WASD | Analógico esquerdo ou direcional | Polegar esquerdo, em qualquer ponto da metade esquerda |
| Carimbar | E ou Espaço | A ou X | Toque em qualquer ponto da metade direita |
| Pausa | Esc ou P | Start | Botão no canto |
| Tela cheia | F11 ou Alt+Enter | — | — |
| Captura de tela | F2 | — | — |
| Gravar vídeo (precisa do ffmpeg) | F3 | — | — |

Todos os dispositivos funcionam ao mesmo tempo. Com o dedo, o gerente anda sempre na velocidade máxima e
para quando o polegar sobe, e os menus têm um direcional, um **OK** e um **X** (voltar) na tela. Antes de
cada minijogo, uma frase diz o que fazer.

| | Minijogo | O que fazer |
|---|---|---|
| <img src="docs/media/images/invasion.png" alt="O gerente carimba uma criatura enquanto a caneca espera" width="220"> | Invasão | Não deixe levarem a caneca |
| <img src="docs/media/images/hallway.png" alt="O gerente corre para a saída verde com a escuridão logo atrás" width="220"> | Corredor | Pegue o que está no fim e fuja da escuridão |
| <img src="docs/media/images/impostor.png" alt="Uma caneca com pernas foge no meio de objetos comuns" width="220"> | Impostor | Ache e carimbe o objeto vivo, 3 vezes |
| <img src="docs/media/images/blackout.png" alt="Uma lanterna paralisa duas criaturas enquanto olhos brilham no escuro" width="220"> | Apagão | O que você ilumina para; aguente |
| <img src="docs/media/images/telephone.png" alt="Oito telefones; quatro tocam e dois mostram os dentes" width="220"> | Telefone | Atenda o telefone sem dentes |
| <img src="docs/media/images/chairs.png" alt="Uma cadeira furiosa ataca ao longo de uma linha vermelha tracejada" width="220"> | Cadeiras | Faça uma cadeira bater na outra |
| <img src="docs/media/images/elevator.png" alt="Funcionários com dentes, um olho só ou a cabeça solta saem dos elevadores" width="220"> | Elevador | Carimbe quem não é humano |
| <img src="docs/media/images/fire.png" alt="Chamas com rosto se espalham pelo carpete" width="220"> | Incêndio | Carimbe as chamas antes que tomem a sala |
| <img src="docs/media/images/maze.png" alt="Um labirinto visto de cima com uma porta verde no canto" width="220"> | Labirinto | Ache 3 portas verdes; as paredes mudam |
| <img src="docs/media/images/endless-meeting.png" alt="Um palestrante atira palavras como DEADLINE no gerente" width="220"> | Reunião infinita | Desvie das palavras até o fim |
| <img src="docs/media/images/boss-copier.png" alt="A copiadora verdadeira explode em papel depois do carimbo" width="220"> | Chefão: Copiadora | Siga a verdadeira e carimbe, 2 vezes |
| <img src="docs/media/images/boss-demon.png" alt="Um demônio furioso varre a sala com o olhar em chamas" width="220"> | Chefão: Demônio | Roube a caneca; pare quando ele olhar |

Em builds Debug, **F9** vence o minijogo atual e **F10** o perde.

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, a regra "o Core não conhece o MonoGame", padrões, coordenadas |
| [2. Como os minijogos funcionam](docs/02-corridors-and-entities/README.pt-BR.md) | Loop do jogo, a técnica de cada minijogo, labirintos, luz |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Adicionar minijogo, chefão, expediente, tela, texto, opção, som; captura; publicação |
| [4. Expedientes, estrelas e dificuldade](docs/04-shifts-and-balance/README.pt-BR.md) | A carreira como dados, estrelas, dificuldade medida por robôs |
| [5. Áudio](docs/05-audio/README.pt-BR.md) | Sons e música sem arquivos |

Regras garantidas pelo build: avisos são erros, sem usings implícitos, tipos de referência anuláveis
e **documentação XML obrigatória** em todo membro público.

## Publicação

`scripts/publish.ps1` roda os testes e gera um pacote autocontido por sistema em
`artifacts/release/<versão>/` ([detalhes](docs/03-how-to/README.pt-BR.md#publicar-uma-versão)).

## Contribuição e licença

Contribuições são bem-vindas: veja [CONTRIBUTING](CONTRIBUTING.pt-BR.md). O código está sob a
[Licença MIT](LICENSE).

## Créditos

Conceito original: [Infinite Backrooms Manager: Entity-Proof Audit](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/infinite-backrooms-manager-entity-proof-audit),
do repositório [project-ideas](https://github.com/cpzjunior/project-ideas). As Backrooms são uma
lenda da internet sobre salas vazias sem fim; as entidades, os textos, a arte e o som daqui são
originais.

Fontes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro (Mark
Simonson), ambas sob a SIL Open Font License (veja `src/InfiniteBackroomsManager/Content/Fonts`).

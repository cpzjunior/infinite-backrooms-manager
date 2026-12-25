| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Infinite Backrooms Manager

Um jogo de minijogos absurdos ambientado nas Backrooms. Você é o gerente de um prédio aparentemente infinito e
tem um carimbo. Proteja uma caneca viva, fuja da escuridão, atenda o telefone sem dentes, apague um incêndio que
tem opinião e tente sobreviver ao expediente.

Este é um **jogo didático**, feito com MonoGame (C#/.NET) e a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por que ele
foi feito assim.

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

- [SDK do .NET 10](https://dotnet.microsoft.com/download)
- Windows, Linux ou macOS (MonoGame DesktopGL)

## Executar

```bash
dotnet run --project src/InfiniteBackroomsManager
dotnet test
```

O primeiro build restaura as ferramentas de conteúdo do MonoGame (`.config/dotnet-tools.json`) e
compila as fontes.

## Como jogar

| | Teclado | Controle |
|---|---|---|
| Andar | Setas ou WASD | Analógico esquerdo ou direcional |
| Carimbar | E ou Espaço | A ou X |
| Pausa | Esc ou P | Start |
| Tela cheia | F11 ou Alt+Enter | — |
| Captura de tela | F2 | — |
| Gravar vídeo (precisa do ffmpeg) | F3 | — |

Teclado e controle funcionam ao mesmo tempo. Antes de cada minijogo, uma frase diz o que fazer.

| Minijogo | O que fazer |
|---|---|
| Invasão | Não deixe levarem a caneca |
| Corredor | Pegue o que está no fim e fuja da escuridão |
| Impostor | Ache e carimbe o objeto vivo, 3 vezes |
| Apagão | O que você ilumina para; aguente |
| Telefone | Atenda o telefone sem dentes |
| Cadeiras | Faça uma cadeira bater na outra |
| Elevador | Carimbe quem não é humano |
| Incêndio | Carimbe as chamas antes que tomem a sala |
| Labirinto | Ache 3 portas verdes; as paredes mudam |
| Reunião infinita | Desvie das palavras até o fim |
| Chefão: Copiadora | Siga a verdadeira e carimbe, 2 vezes |
| Chefão: Demônio | Roube a caneca; pare quando ele olhar |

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

`scripts/publish.ps1` roda os testes e gera um zip autocontido por sistema em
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

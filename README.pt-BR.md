| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Infinite Backrooms Manager

Um jogo de gerenciamento absurdo ambientado nas Backrooms. Você administra o almoxarifado de um
prédio aparentemente infinito: encontre os objetos que surgem nos corredores, descubra o que há de
errado com eles, guarde-os na prateleira certa, entregue os pedidos e carimbe INDEFERIDO em
quem vier roubar o estoque.

Este é um **jogo didático**, feito com MonoGame (C#/.NET) e a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por que ele
foi feito assim.

## Recursos

- **Corredores infinitos:** cada sala é calculada a partir do próprio endereço. Dá para andar para
  sempre em uma direção e ainda achar o caminho de volta.
- **Sem mapa:** você tem placas, móveis para reconhecer as salas e setas de fita. Mais adiante,
  algumas placas mentem.
- **Classificação:** objetos respiram, pingam, zumbem ou tremulam. Quando fazem duas coisas ao mesmo
  tempo, a ordem do manual decide, e a gerência vive mudando essa ordem.
- **Três entidades:** o Emprestador rouba, o Arrumador troca de prateleira e o Roedor danifica. Elas
  agem mesmo com você a três salas de distância.
- **Fenômenos:** apagões, corredores que mudam quando ninguém olha e cópias impossíveis.
- **Auditoria:** no fim, as prateleiras são comparadas com o registro. Três estrelas: pedidos,
  estoque e nenhuma divergência.
- **Dez turnos de carreira**, cada um com uma ideia nova, e um **turno rápido** com as suas regras.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch), três volumes, teclado ou
  controle, tela cheia, 4 temas de cores e uma chave para os efeitos de movimento.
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
| Usar (pegar, catalogar, guardar, retirar, entregar) | E ou Espaço | A |
| Carimbo | Q | X |
| Colar uma seta de fita no chão | T | Y |
| Ficha de catálogo | Esquerda/direita e E, ou 1 a 5; Esc fecha | Esquerda/direita e A; B fecha |
| Pausa | Esc ou P | Start |
| Tela cheia | F11 ou Alt+Enter | — |
| Captura de tela | F2 | — |
| Gravar vídeo (precisa do ffmpeg) | F3 | — |

1. Saia por qualquer porta. "Avistado", na barra, mostra a direção e a distância, a partir do
   almoxarifado, do último objeto avistado.
2. Você carrega dois objetos. Na **mesa** (à esquerda), escreva a categoria; o relógio não para.
3. Guarde-os na **prateleira** com o mesmo ícone, ou entregue no **balcão** (à direita) se alguém
   pediu aquela categoria.
4. Quando o alarme tocar, volte. Um carimbo ou um toque faz o ladrão largar o objeto. Se ele
   escapou, siga os flocos de isopor.
5. Três pedidos vencidos e você é demitido.

Em builds Debug, **F9** conclui o turno e **F10** demite você na hora.

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, a regra "o Core não conhece o MonoGame", padrões, coordenadas |
| [2. Corredores e entidades](docs/02-corridors-and-entities/README.pt-BR.md) | Loop do jogo, mundos infinitos com um hash, o caminho de casa, máquinas de estado |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Adicionar tela, texto, opção, turno, categoria, entidade, som; captura; publicação |
| [4. Turnos, estrelas e balanceamento](docs/04-shifts-and-balance/README.pt-BR.md) | Regras como dados, pontuação, dificuldade medida por simulação |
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

| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Arquitetura

O jogo inteiro segue uma regra: **`Core/` não conhece o MonoGame**. Todo o resto existe para mostrar o
que acontece no Core ou para dizer a ele o que o jogador quer.

```text
Input ──ManagerCommand──▶ Core (WorkShift) ──eventos──▶ Scenes, Audio
                              │
                              └──estado só de leitura──▶ Rendering
```

Para quem vem de aplicações de negócio: o Core é a camada de domínio, as cenas são os controllers e o
MonoGame é o framework web. Útil, substituível e mantido do lado de fora.

## Pastas

| Pasta | Responsabilidade | Pode depender de |
|---|---|---|
| `Core/Halls` | O prédio infinito: endereços, salas, portas, caminhos | Só .NET |
| `Core/Stock` | Objetos, manual, prateleiras, registro, pedidos | Só .NET |
| `Core/Entities` | Quem visita e o que faz | Só .NET |
| `Core/Shifts` | Regras, catálogo da carreira, progresso | Só .NET |
| `Core/Simulation` | Bots que jogam para medir a dificuldade | Só .NET |
| `Scenes/` | Uma classe por tela; conecta tudo | Tudo |
| `Rendering/` | Primitivas, arte, escuridão, captura | Core, MonoGame |
| `Input/`, `Audio/` | Dispositivos em comandos; sintetizador | Core, MonoGame |
| `UI/`, `Localization/`, `Settings/` | Menus, textos, preferências salvas | Core |

O que se ganha: os 83 testes nunca abrem uma janela, e dá para simular milhares de turnos inteiros
para balancear o jogo ([capítulo 4](../04-shifts-and-balance/README.pt-BR.md#balanceamento-por-simulação)).

## Padrões e onde encontrá-los

| Padrão | Onde | Por quê |
|---|---|---|
| Composition root | `BackroomsGame.LoadContent` | Serviços criados uma vez, em um só lugar legível |
| Máquina de estados | `SceneManager`, `EntityCrew` | Uma tela ativa; uma atividade por entidade |
| Observer | `Core/Events/EventBus.cs` | O turno diz "um objeto foi roubado"; som e aviso reagem |
| Strategy | `IManagerController` | Teclado, controle e bot são intercambiáveis |
| Command | `ManagerCommand` | Controladores pedem; `WorkShift` decide |
| Dados em vez de código | `ShiftCatalog`, `EntityCatalog`, `StoreroomPlan` | Uma variação nova é uma entrada nova, não um `if` novo |

### Eventos, na prática

```csharp
Listen<ItemStolen>(stolen =>
{
    Services.Audio.Play(SoundCue.Trouble);
    ShowBanner(Text.Format("banner.stolen", Text.Get($"side.{stolen.To}")), theme.Bad);
});
```

`EntityCrew` publicou o evento sem saber que existe som. As cenas assinam em `Enter` e descartam em
`Exit`; esquecer a segunda metade deixaria telas mortas reagindo para sempre.

### Uma pergunta, uma resposta

O que o botão de usar faz? `WorkShift.CurrentInteraction` responde com uma `Interaction`: pegar,
catalogar, consertar, guardar, retirar, entregar, ou o motivo de não dar. O HUD a mostra como dica,
`Use()` a executa e o bot a consulta. Como os três perguntam ao mesmo método, a dica nunca promete
algo que o botão não faz.

### Duas verdades sobre o estoque

`Inventory` separa as **prateleiras** (o que há) do **registro** (o que deveria haver). As entidades
só mudam as prateleiras. A auditoria é a diferença entre os dois, como a contagem de estoque em um
sistema de almoxarifado de verdade.

## Sistemas de coordenadas

1. **Salas:** `RoomCoord(X, Y)`, com o almoxarifado em (0, 0). Não há limite em nenhuma direção.
2. **Células:** 32 colunas por 16 linhas em cada sala. Paredes e caminhos usam células.
3. **Pixels da sala:** 1280x640, 40 por célula. O movimento usa pixels.
4. **Tela virtual:** sempre 1280x720, com um HUD de 80 pixels no alto. `RoomLayout` converte.
5. **Janela:** qualquer tamanho. `Renderer` escala a tela virtual e adiciona barras pretas.

Exemplo: a célula (3, 2) tem centro em (3,5 x 40, 2,5 x 40) = (140, 100) na sala e em (140, 180) na
tela virtual.

## Sementes em vez de acaso

`WorkShift` recebe uma semente e cria um gerador aleatório por assunto: objetos, manual, pedidos,
entidades. A mesma semente com os mesmos comandos dá exatamente o mesmo turno, e roubar uma caneca não
muda os pedidos que chegam. O teste `A_simulated_shift_is_repeatable` depende disso.

Próximo: [2. Corredores e entidades](../02-corridors-and-entities/README.pt-BR.md)

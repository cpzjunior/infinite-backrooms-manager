| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Arquitetura

O jogo inteiro segue uma regra: **`Core/` não conhece o MonoGame**. Todo o resto existe para mostrar o
que acontece no Core ou para dizer a ele o que o jogador quer.

```text
MinigameScene ──MinigameCommand──▶ Core (MinigameShift ▶ Minigame) ──eventos──▶ sons, partículas
                                        │
                                        └──estado só de leitura──▶ MinigameArt
```

Para quem vem de aplicações de negócio: o Core é a camada de domínio, as cenas são os controllers e o
MonoGame é o framework web. Útil, substituível e mantido do lado de fora.

## Pastas

| Pasta | Responsabilidade | Pode depender de |
|---|---|---|
| `Core/Shifts` | Os minijogos, a sequência do expediente, a carreira | Só .NET |
| `Core/Halls`, `Core/Stock`, `Core/Entities` | Medidas da sala, objetos, criaturas | Só .NET |
| `Core/Events` | O canal de eventos | Só .NET |
| `Scenes/` | Uma classe por tela; conecta tudo | Tudo |
| `Rendering/` | Primitivas, arte, escuridão, captura | Core, MonoGame |
| `Input/`, `Audio/` | Teclado e controle; sintetizador | Core, MonoGame |
| `UI/`, `Localization/`, `Settings/` | Menus, textos, preferências salvas | Core |

O que se ganha: os testes nunca abrem uma janela, e robôs jogam centenas de partidas por segundo para medir a
dificuldade ([capítulo 4](../04-shifts-and-balance/README.pt-BR.md#dificuldade-medida-por-robôs)).

## Padrões e onde encontrá-los

| Padrão | Onde | Por quê |
|---|---|---|
| Composition root | `BackroomsGame.LoadContent` | Serviços criados uma vez, em um só lugar legível |
| Máquina de estados | `SceneManager`, `MinigameShift`, `DemonGame` | Uma tela, uma fase, um olhar por vez |
| Template method | `Minigame.Update` | A ordem é sempre a mesma; cada minijogo só preenche os passos |
| Observer | `Core/Events/EventBus.cs` | O minijogo diz "acertou"; som e tremor reagem |
| Command | `MinigameCommand` | Teclado, controle e robô pedem do mesmo jeito |
| Dados em vez de código | `ShiftCatalog` | Um expediente novo é uma entrada nova, não um `if` novo |

### Eventos, na prática

```csharp
case MinigameMoment.StampHit:
    Services.Audio.Play(SoundCue.StampHit);
    _effects.Shake(8f);
    break;
```

O minijogo publicou `MinigameHappened` sem saber que existe som. A cena assina em `Enter` e descarta em `Exit`;
esquecer a segunda metade deixaria telas mortas reagindo para sempre.

## Sistemas de coordenadas

1. **Pixels da sala:** 1280x640. As regras usam só eles. O Corredor é mais comprido: 3560.
2. **Tela virtual:** sempre 1280x720, com uma barra de 80 pixels no alto. `RoomLayout` converte.
3. **Janela:** qualquer tamanho. `Renderer` escala a tela virtual e adiciona barras pretas.

Exemplo: o ponto (140, 100) da sala fica em (140, 180) na tela virtual.

## Sementes em vez de acaso

Todo minijogo recebe uma semente. A mesma semente com os mesmos comandos dá exatamente a mesma partida, e por
isso um teste pode dizer "na semente 5, o Demônio só vê quem anda".

Próximo: [2. Como os minijogos funcionam](../02-corridors-and-entities/README.pt-BR.md)

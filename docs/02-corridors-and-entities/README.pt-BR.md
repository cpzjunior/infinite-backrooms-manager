| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Corredores e entidades

## O loop do jogo

O MonoGame chama `Update` e `Draw` 60 vezes por segundo. `WorkShift.Update` recebe os segundos desde o
último passo, limitados a 1/30: um quadro lento desacelera o jogo em vez de deixar alguém atravessar
uma parede. A 250 pixels por segundo, um passo move o gerente 250 / 60 = 4,2 pixels.

`RoomMap.Move` tenta cada eixo separadamente. Andar na diagonal contra uma parede perde só o eixo
bloqueado, e o corpo desliza por ela. As diagonais são normalizadas antes; sem isso, seriam 41% mais
rápidas (a raiz quadrada de 2).

## Um prédio sem fim

Ninguém consegue guardar infinitas salas, então nada é guardado. Uma sala é uma **função pura** de três
coisas: a semente do turno, o endereço e a época.

```csharp
public static uint Hash(int seed, int a, int b, int c = 0, int d = 0)
```

`Noise.Hash` mistura números até o resultado parecer aleatório, mas a mesma entrada sempre dá a mesma
saída. Pergunte sobre a sala (-31, 47) agora ou depois de uma hora andando: a resposta é a mesma. O
último parâmetro separa as perguntas: 2 é "qual móvel?", 3 é "por onde se volta?".

`RoomGenerator` transforma a resposta em paredes: pilares, divisórias, cubículos ou pura bagunça. Duas
regras deixam toda sala justa:

1. Os dois corredores centrais ficam sempre livres, então todas as portas se conectam.
2. Um preenchimento (*flood fill*) começa no meio, e o piso que ele não alcança vira parede. Nenhum
   objeto fica onde ninguém pode ir.

### Portas: os dois lados precisam concordar

Uma porta pertence a duas salas. Se cada uma decidisse sozinha, você sairia por uma porta que não
existe do outro lado. Por isso `Corridors.IsOpen` sempre faz a pergunta a partir da sala mais a oeste
ou ao norte do par, não importa de que lado você esteja.

### O caminho de casa

Com portas ao acaso, uma sala poderia ficar sem saída. Então cada sala tem uma porta **sempre** aberta,
que leva a uma sala mais próxima do almoxarifado:

```text
(2,1) ─▶ (1,1) ─▶ (1,0) ─▶ (0,0)
```

Cada passo reduz a distância em um. De (2, 1), a volta leva exatamente 3 salas, seja qual for a
semente. Em termos de grafos, essas portas formam uma *árvore geradora* com raiz no almoxarifado. As
outras portas são atalhos (45% dos pares restantes). As placas no chão apontam o caminho de casa, menos
as que mentem nos turnos avançados; mesmo essas apontam para uma porta real.

### Paredes móveis

Quando os corredores mudam, um contador chamado **época** cresce, e todo hash que o inclui muda. É só
isso que é preciso para reconstruir um prédio infinito. Algumas coisas ficam de propósito:

- O caminho de casa ignora a época, então ninguém fica preso.
- Os móveis também: o bebedouro continua dizendo onde você está.
- Uma sala com **fita** fica *fixada*: ela lembra a época antiga. O mesmo vale para qualquer sala com
  alguém dentro, porque as Backrooms só se mexem quando ninguém está olhando.

Uma porta entre uma sala fixada e uma livre usa a época mais antiga das duas; sem isso, a sala fixada
perderia portas quando a vizinha mudasse. Objetos que ficariam dentro de uma parede nova vão para a
célula livre mais próxima.

## Achar o caminho dentro da sala

As entidades usam uma **busca em largura** (`RoomPaths.NextStep`). Ela se espalha a partir do destino
como água, uma célula por vez, até tocar quem anda; a célula que o tocou é o próximo passo. Em uma
sala de 512 células, isso é barato o bastante para repetir a cada célula.

## Entidades

| Entidade | Velocidade (com carga) | Tempo na prateleira | O que faz |
|---|---|---|---|
| Emprestador (`Borrower`) | 150 (165) | 3 s | Leva um objeto e o deixa a uma ou duas salas |
| Arrumador (`Rearranger`) | 135 | 2,5 s | Muda até dois objetos de prateleira |
| Roedor (`Gnawer`) | 110 | 5 s | Danifica até três objetos |

Cada uma é uma pequena **máquina de estados**:

```text
Approaching ─▶ Working ─▶ Leaving ─▶ Gone
                  │           └─▶ Hiding ─▶ Gone   (Borrower, com o objeto)
                  └─▶ Moving ─▶ Approaching        (Rearranger)
qualquer estado ──carimbo──▶ Stunned ─▶ Leaving
```

`EntityCrew` as move em todas as salas, não só na que está na tela: o roubo acontece mesmo sem você
ver. O que torna isso justo:

- Um alarme e um aviso anunciam toda visita.
- O tempo na prateleira é tempo para reagir, e uma barra vermelha o mostra.
- Todas são bem mais lentas que o gerente (250): quem percebe a tempo as alcança.
- O Emprestador deixa flocos de isopor, que duram 45 segundos.

## Apagões

Várias luzes não podem ser desenhadas como "imagens escuras com um furo", porque uma escureceria o
furo da outra. `Renderer.DrawDarkness` preenche de preto uma imagem à parte, *apaga* onde há luz e põe
o resultado sobre a sala. É só imagem: as regras não mudam no escuro.

Anterior: [1. Arquitetura](../01-architecture/README.pt-BR.md) · Próximo: [3. Receitas](../03-how-to/README.pt-BR.md)

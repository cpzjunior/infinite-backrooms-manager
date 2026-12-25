| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Áudio: sons e música sem arquivos de áudio

O jogo não traz arquivos `.wav` nem `.mp3`. Todo som é **sintetizado em código** na abertura e entregue ao
MonoGame como `SoundEffect`.

## Como se faz um som

Som é uma lista de números (*amostras*), dezenas de milhares por segundo, que descrevem como o alto-falante
se move. `ToneGenerator` os escreve em quatro passos:

1. **Oscilador:** uma onda que se repete. A *quadrada* soa áspera, a *triangular* soa macia.
2. **Deslize de altura:** subir soa como notícia boa, descer soa como notícia ruim.
3. **Envelope:** uma subida de 4 ms evita estalos, depois o som se apaga.
4. **PCM de 16 bits:** cada amostra vira um número de -32768 a 32767.

Exemplo: `Generate(420f, 640f, 0.08f, Waveform.Triangle, 0.38f)`, pegar um objeto, dura 80 ms. São
44100 x 0,08 = 3528 amostras.

## Os sons de um turno

| Som | Receita | Sensação |
|---|---|---|
| `PickUp`, `Store` | Triângulos curtos, subindo e descendo | Mãos trabalhando |
| `Label` | Triângulo, 720 a 900 Hz, 100 ms | O clique de uma caneta |
| `Deliver` | Triângulo, 523 a 1046 Hz, 300 ms | Uma oitava de alívio |
| `Returned`, `Complaint` | Descendo | Papelada |
| `OrderArrives` | Triângulo, quase fixo em 880 Hz | Campainha de balcão |
| `Alarm` | Quadrada, 620 a 410 Hz, 400 ms | Largue tudo e corra |
| `Trouble` | Quadrada, 340 a 180 Hz | Tarde demais |
| `Stamp`, `StampHit` | Muito grave, muito curto | Borracha no papel; borracha na testa |
| `LightsOut` | Triângulo, 300 a 60 Hz, 600 ms | Um gerador que morre |
| `HallsShift` | Triângulo, 70 a 48 Hz, 900 ms | O prédio se vira dormindo |

O som importa mais aqui do que na maioria dos jogos: sem mapa e com entidades agindo em salas que você não
vê, o alarme é a única coisa que alcança você em qualquer lugar. Por isso ele é áspero, desce e não se parece
com nenhum outro.

`Trouble` serve a três desgraças. A altura muda na hora de tocar (`AudioService.Play(cue, pitch)`): mais aguda
para o Arrumador, mais grave para o Roedor.

## A música

`Audio/Music/` contém um pequeno sintetizador. `MenuTheme` é a partitura: **música de elevador**, para um
elevador que nunca chega. É uma bossa nova preguiçosa de 16 compassos a 92 BPM em fá maior, original deste
jogo.

- **Acordes:** Fmaj7 - Dm7 - Gm7 - C7. As sétimas a deixam macia; a terceira parte começa mais escura, em Bb e
  Am7.
- **Baixo:** a fundamental e depois a quinta, pouco antes do terceiro tempo. Essa nota adiantada é a bossa
  nova.
- **Acordes fora do tempo**, como um violão em saguão de hotel.
- `SongRenderer` transforma a partitura em amostras e as suaviza com um filtro passa-baixa.

### Regras que a mantêm agradável por horas

| Regra | Por quê | Quem confere |
|---|---|---|
| Melodia só em F G A C D (pentatônica de fá maior) | Poucos choques com os acordes | `MusicTests` |
| Nada acima de G5 (784 Hz) | Agudos cansam o ouvido | `MusicTests` |
| Um ciclo completo de 16 compassos | A repetição nunca tropeça | `MusicTests` |
| Toda nota termina dentro do ciclo | Nada é cortado ao recomeçar | `MusicTests` |
| Pico de 0,55 | Nunca mais alta que o jogo | `MusicTests` |
| Pausas e uma parte sem bateria | O ouvido descansa | — |

`MusicService` a toca nos menus e na pausa, abaixa durante os turnos e continua de onde parou.

Anterior: [4. Turnos, estrelas e balanceamento](../04-shifts-and-balance/README.pt-BR.md) · Voltar ao [README](../../README.pt-BR.md)

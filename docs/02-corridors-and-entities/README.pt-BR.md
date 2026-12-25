| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Como os minijogos funcionam

## O que todos têm em comum

O MonoGame chama `Update` 60 vezes por segundo. `Minigame.Update` recebe os segundos desde o último passo,
limitados a 1/30: um quadro lento desacelera o jogo em vez de deixar alguém atravessar uma parede. A ordem é
sempre a mesma:

1. O relógio anda.
2. O gerente anda. `Constrain` diz onde ele pode parar. As diagonais são normalizadas; sem isso, seriam 41% mais
   rápidas (a raiz quadrada de 2).
3. O carimbo desce, se o botão foi apertado. Errar custa 0,75 s de espera e acertar custa 0,3 s, então apertar sem
   parar é um mau plano.
4. `Advance` move todo o resto.
5. Se o tempo acabou, `OutcomeAtTheEnd` decide: em alguns minijogos aguentar é vencer, em outros é perder.

## A ideia por trás de cada um

| Minijogo | Técnica |
|---|---|
| Invasão | A caneca foge da criatura mais próxima, então o perigo muda de lugar |
| Corredor | A escuridão nunca fica mais de 620 pixels atrás: a perseguição não esfria |
| Impostor | O objeto vivo só se mexe com você a mais de 150 pixels |
| Apagão | Um produto escalar diz se algo está dentro do cone de luz |
| Telefone | Os dentes aparecem e somem: é preciso olhar duas vezes |
| Cadeiras | A mira trava 0,25 s antes do ataque; esse instante é a hora de desviar |
| Elevador | Nunca há mais de dois humanos seguidos: esperar é chato |
| Incêndio | Cada chama acende uma vizinha: o crescimento é exponencial |
| Labirinto | Uma árvore geradora garante um caminho entre quaisquer duas células |
| Reunião infinita | Os ataques vêm sempre na mesma ordem: dá para aprender |
| Copiadora | A verdadeira participa da maioria das trocas; olhar parado não basta |
| Demônio | 0,18 s de tolerância: o jogador precisa de tempo para soltar a tecla |

## O labirinto por dentro

As paredes ficam **entre** as células, então cada célula só guarda se o lado leste e o lado sul estão abertos.
`MazeGame.Build` começa em uma célula qualquer e anda para uma vizinha ainda não visitada, abrindo a parede. Sem
vizinhas novas, volta um passo. Quando não há mais para onde voltar, todas as células foram visitadas e existe
exatamente um caminho entre duas delas: uma *árvore geradora*. Depois, algumas paredes a mais caem, para haver
desvios.

A colisão não testa paredes uma a uma. Ela pergunta em que célula o gerente está e o segura nos lados fechados.
Assim, uma parede nova nunca cai em cima dele: basta aplicar a mesma regra outra vez.

## O cone de luz

```csharp
Vector2.Dot(delta / distance, Facing) > MathF.Cos(LightHalfAngle)
```

O produto escalar de dois vetores de tamanho 1 é o cosseno do ângulo entre eles. Se ele for maior que o cosseno da
metade da abertura, o ponto está iluminado.

Para desenhar, várias luzes não podem ser "imagens escuras com um furo", porque uma escureceria o furo da outra.
`Renderer.DrawDarkness` preenche de preto uma imagem à parte, *apaga* onde há luz e põe o resultado sobre a sala.

Anterior: [1. Arquitetura](../01-architecture/README.pt-BR.md) · Próximo: [3. Receitas](../03-how-to/README.pt-BR.md)

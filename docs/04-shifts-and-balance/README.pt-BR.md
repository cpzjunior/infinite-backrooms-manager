| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Expedientes, estrelas e dificuldade

## A carreira

Cada expediente tem de 1 a 3 minijogos e termina com um chefão. O asterisco marca a versão difícil:

| # | Expediente | Minijogos | Chefão |
|---|---|---|---|
| 1 | Primeiro dia | Invasão | Copiadora |
| 2 | Central de atendimento | Telefone, Corredor | Demônio |
| 3 | Novos contratados | Elevador, Impostor | Copiadora |
| 4 | Móveis revoltados | Cadeiras, Apagão | Demônio |
| 5 | Treino de incêndio | Incêndio, Invasão\* | Copiadora\* |
| 6 | Prédio em reforma | Labirinto, Impostor\*, Cadeiras\* | Demônio\* |
| 7 | Dia de reunião | Reunião, Elevador\*, Corredor\* | Copiadora\* |
| 8 | A grande auditoria | Incêndio\*, Apagão\*, Reunião\* | Demônio\* e Copiadora\* |

<img src="../media/images/career.png" alt="Tela da carreira: oito expedientes, estrelas e os minijogos do escolhido" width="640">

Cada linha é uma entrada do `ShiftCatalog`. Um minijogo é sempre fácil na primeira vez que aparece, e os chefões se
alternam; dois testes conferem isso. Passar em um expediente abre o próximo.

## Advertências e estrelas

- Perder um minijogo é uma advertência, e o expediente segue.
- Perder de um chefão também é, e **o outro** chefão toma o lugar dele. Ninguém sai sem vencer um.
- A terceira advertência demite você.

| Advertências | Estrelas |
|---|---|
| 0 | 3 |
| 1 | 2 |
| 2 | 1 |
| 3 | Demitido |

<img src="../media/images/audit.png" alt="Relatório de auditoria aprovado, com três estrelas" width="640">

Vale o melhor resultado de cada expediente. Ele fica em `career.json`, na pasta de dados do jogo.

## Turno rápido

Escolha um minijogo ou o sorteio, a dificuldade e se haverá chefão. No sorteio, `MinigameDeck` distribui os minijogos
como cartas: nenhum volta antes de todos os outros aparecerem. Turnos rápidos não dão estrelas.

## Dificuldade medida por robôs

Três robôs simples jogaram 300 partidas de cada minijogo. Eles diferem no tempo de reação e na atenção. A tabela
mostra quantas venceram (fraco / médio / forte):

| Minijogo | O que fazer | Fácil | Difícil |
|---|---|---|---|
| Invasão | Não deixe levarem a caneca | 100% / 100% / 100% | 95% / 100% / 100% |
| Corredor | Pegue o que está no fim e fuja da escuridão | 99% / 100% / 100% | 50% / 93% / 99% |
| Impostor | Ache e carimbe o objeto vivo, 3 vezes | 87% / 99% / 100% | 92% / 100% / 100% |
| Apagão | O que você ilumina para; aguente | 100% / 100% / 100% | 93% / 98% / 98% |
| Telefone | Atenda o telefone sem dentes | 70% / 96% / 100% | 23% / 73% / 100% |
| Cadeiras | Faça uma cadeira bater na outra | 93% / 95% / 94% | 86% / 92% / 90% |
| Elevador | Carimbe quem não é humano | 61% / 84% / 99% | 35% / 65% / 94% |
| Incêndio | Carimbe as chamas antes que tomem a sala | 100% / 100% / 100% | 49% / 63% / 94% |
| Labirinto | Ache 3 portas verdes; as paredes mudam | 26% / 100% / 100% | 9% / 100% / 100% |
| Reunião infinita | Desvie das palavras até o fim | 88% / 95% / 97% | 74% / 88% / 94% |
| Chefão: Copiadora | Siga a verdadeira e carimbe, 2 vezes | 93% / 98% / 100% | 75% / 93% / 98% |
| Chefão: Demônio | Roube a caneca; pare quando ele olhar | 78% / 100% / 100% | 15% / 100% / 100% |

Como ler:

- Os robôs dizem se um minijogo é possível e se a versão difícil é mesmo mais difícil. Não dizem se ele é divertido.
  Uma versão anterior deste jogo tinha um primeiro turno que todo robô concluía e que confundiu a primeira pessoa que
  jogou.
- No Apagão eles enxergam no escuro, então uma pessoa perde mais do que a tabela mostra.
- No Labirinto o robô fraco para de propósito a cada poucos passos. É ele que está perdido, não o labirinto.

## Modo debug

Em builds Debug (o padrão do `dotnet run`), **F9** vence o minijogo atual e **F10** o perde. O resultado passa pelo
caminho normal, então advertências, estrelas e save são reais. Para recomeçar, use **Apagar progresso da carreira**.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)

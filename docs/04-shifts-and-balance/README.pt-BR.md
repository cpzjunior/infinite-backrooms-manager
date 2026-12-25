| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Turnos, estrelas e balanceamento

## Uma ideia por turno

| # | Turno | Estrelas para abrir | Pedidos / estoque | Ideia nova |
|---|---|---|---|---|
| 1 | Primeiro dia | 0 | 2 / 4 | Pegar, catalogar, guardar, entregar |
| 2 | O salão que zumbe | 1 | 4 / 4 | Quarta categoria; objetos a duas salas; fita |
| 3 | Achados e perdidos | 2 | 5 / 6 | O Emprestador |
| 4 | Manual revisado | 3 | 5 / 4 | Dois sintomas e manual embaralhado |
| 5 | Economia de energia | 5 | 6 / 4 | Apagões |
| 6 | O vizinho caprichoso | 7 | 6 / 7 | O Arrumador |
| 7 | Paredes móveis | 9 | 6 / 3 | Corredores que mudam, placas que mentem, objetos a três salas |
| 8 | Hora do almoço | 11 | 7 / 7 | O Roedor e os consertos |
| 9 | Cópia carbono | 13 | 7 / 8 | Cópias impossíveis e quinta categoria |
| 10 | A grande auditoria | 15 | 8 / 8 | Tudo ao mesmo tempo |

Cada linha é uma entrada do `ShiftCatalog` que muda só o que difere de `ShiftRules.Default`.

## Estrelas

1. **Pedidos:** entregue o número exigido sem ser demitido. Sem esta, não há as outras.
2. **Estoque:** objetos suficientes na prateleira certa, com etiqueta e intactos.
3. **Auditoria limpa:** nenhuma divergência.

A segunda e a terceira puxam para lados opostos: mais objetos significam mais a proteger. Vale o melhor
resultado de cada turno, e os turnos abrem pelo **total** de estrelas. Quem travar pode voltar e melhorar
um turno anterior. `The_catalog_is_complete_and_can_be_finished` garante que duas estrelas por turno
sempre bastam.

## O manual

Um objeto pertence à **primeira** categoria da lista cujo sintoma ele mostra. Com o manual *Úmido, Vivo,
Zumbidor, Comum*, algo que respira e pinga é úmido. Com *Vivo* no topo, o mesmo objeto é vivo.

`ItemFactory` trabalha de trás para a frente: escolhe primeiro a categoria e depois pode somar um sintoma
enganoso de **mais abaixo** na lista. Por isso todo objeto tem exatamente uma resposta certa, e o jogador
sempre tem a informação necessária para achá-la.

Etiqueta errada não é punida na hora. Ela volta do balcão ou estraga a auditoria: o erro custa tempo, não
uma vida.

## Pedidos

Pedidos novos só pedem categorias que **existem** em algum lugar: numa prateleira, nas suas mãos ou
perdidas em um corredor. Um pedido impossível seria punição sem motivo. No máximo três ficam abertos ao
mesmo tempo, e cada um que vence é uma reclamação. A terceira encerra o turno.

## A auditoria

| Resultado | Significado |
|---|---|
| Correto | Prateleira certa, com etiqueta, intacto |
| Prateleira errada | Não pertence àquela prateleira (etiqueta errada ou o Arrumador) |
| Sem etiqueta | Na prateleira sem registro (uma cópia impossível) |
| Danificado | Mastigado e não consertado |
| Ausente | No registro, mas não está em prateleira, nem entregue, nem nas suas mãos |

**Pontos** = 100 por entrega + 40 por objeto correto - 40 por divergência - 60 por reclamação, nunca abaixo
de zero. Exemplo: 6 entregas, 7 corretos, 2 divergências e 1 reclamação dão 600 + 280 - 80 - 60 = 740.

## Turno rápido

`QuickShiftSettings.ToRules` transforma o menu em um `ShiftRules`. O número de pedidos segue a duração: um
turno de 3 minutos recebe cerca de (180 - 10) / 20 = 8,5 pedidos e exige 65% deles, o que arredonda para 6.
Turnos rápidos não dão estrelas.

## Balanceamento por simulação

`ManagerBot` joga com o mesmo `ManagerCommand` de uma pessoa. Três perfis diferem no tempo que pensam e na
frequência com que leem mal dois sintomas, erram a porta ou não notam uma entidade. Esta é a parcela de 200
turnos concluídos e, entre parênteses, a média de estrelas:

| Turno | Fraco | Médio | Forte |
|---|---|---|---|
| Primeiro dia | 100% (2,37) | 100% (2,92) | 100% (2,98) |
| O salão que zumbe | 99% (2,25) | 100% (2,68) | 100% (2,84) |
| Achados e perdidos | 98% (1,02) | 99% (1,86) | 99% (2,83) |
| Manual revisado | 80% (0,91) | 98% (1,63) | 97% (2,44) |
| Economia de energia | 74% (0,79) | 95% (1,36) | 99% (2,38) |
| O vizinho caprichoso | 86% (1,18) | 95% (1,89) | 99% (2,85) |
| Paredes móveis | 74% (0,82) | 95% (1,64) | 98% (2,35) |
| Hora do almoço | 66% (0,70) | 94% (1,52) | 99% (2,86) |
| Cópia carbono | 56% (0,58) | 84% (1,43) | 91% (2,42) |
| A grande auditoria | 33% (0,33) | 73% (0,99) | 90% (2,19) |

Como ler:

- O primeiro turno é seguro para qualquer um; o último ainda barra um jogador fraco em duas de cada três
  vezes.
- Concluir está ao alcance de um jogador médio em todos. O que separa os jogadores são as **estrelas**.
- Os bots sabem onde estão os objetos e enxergam no escuro. Pessoas não, então Economia de energia e Paredes
  móveis são mais difíceis do que a tabela mostra. O bot forte é um teto, não uma meta.

Uma lição das primeiras rodadas: o bot forte ficava parado metade do turno. Ele escolhia sempre a mais
próxima de duas salas à mesma distância, e a resposta mudava a cada passo. Uma simulação só é tão boa quanto
seus bots: observe o que eles fazem antes de confiar nos números.

`BalanceTests` repete uma versão pequena disso a cada `dotnet test`. Ainda não há dados de testes com
pessoas.

## Modo debug

Em builds Debug (o padrão do `dotnet run`), **F9** conclui o turno e **F10** demite você. Os dois passam pelo
fim normal, então relatório, estrelas e save são reais. Para recomeçar, use **Apagar progresso da carreira**
na tela de carreira.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)

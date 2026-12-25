| 🇺🇸 [en](CONTRIBUTING.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|

# Como contribuir

Contribuições para o Infinite Backrooms Manager são bem-vindas. Este é um jogo didático: o código é
feito para ser lido tanto quanto jogado. Correções, ajustes de balanceamento, traduções, documentação
e código mais claro contam igualmente.

## Issues

Para um bug, informe se possível: versão do jogo (no menu principal) e sistema operacional, tipo de
controle, turno, passos para reproduzir e o que você esperava. Para uma ideia, explique como ela muda
o jeito de jogar. Discuta mudanças grandes em uma issue antes.

## Pull requests

Mantenha o foco e explique o que mudou e por quê. Antes de abrir:

* Rode `dotnet build` e `dotnet test`. Avisos são erros.
* Jogue a mudança ao menos uma vez: testes não mostram se algo é divertido.

## Diretrizes de código

* Mantenha `Core/` sem MonoGame.
* Comunique por eventos (`EventBus`), não por chamadas diretas entre sistemas.
* Documente todo membro público com `/// <summary>` e escreva cada `using` explicitamente.
* Escreva comentários em inglês e explique o porquê, não só o quê.
* Adicione ou atualize testes para mudanças em `Core/`.
* Baseie mudanças de balanceamento na [simulação](docs/03-how-to/README.pt-BR.md#ajustar-a-dificuldade).

## Tom

O humor é burocrático, não macabro: o terror é a papelada. Sem sangue e sem piadas com pessoas ou
empresas reais. Não adicione entidades, nomes ou imagens de outras obras das Backrooms; as nossas são
originais.

## Traduções

Os textos ficam em `scripts/generate-texts.cs`, com os cinco idiomas lado a lado. Adicione a linha lá
e rode `dotnet run scripts/generate-texts.cs`; nunca edite os JSON à mão. Use só caracteres Latin-1 e
textos curtos. Mudanças na documentação devem chegar a todos os formatos; se não puder traduzir, mude
a versão em inglês e avise.

## Recursos visuais e sonoros

A arte usa formas primitivas e o áudio é sintetizado. Não adicione imagens, sons, músicas ou fontes
que você não tenha direito de compartilhar.

## Licença

Ao contribuir, você concorda que suas contribuições sejam distribuídas sob a
[Licença MIT](LICENSE).

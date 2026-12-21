# 0009: Documentos do tratamento guardados na base de dados cifrada

**Estado:** aceite, 21 de dezembro de 2026

## Contexto

O utilizador quer ter à mão o plano do dentista, faturas ou receitas, em PDF ou fotografia. São dados de saúde: não podem ficar na galeria nem em pastas que outras apps leiam, e a app não tem servidor (ADR 0002).

Há duas formas de os guardar cifrados:

- **Ficheiros na pasta privada, cifrados um a um:** mais escalável, mas obriga a gerir outra chave, os nomes dos ficheiros e a consistência com a base de dados.
- **Linhas da base de dados SQLCipher que já existe (ADR 0004 e 0007):** a cifra, a chave do Android Keystore e a cópia de segurança futura já cobrem tudo, num único ficheiro.

## Decisão

- Cada documento é uma linha da tabela `documents`, com nome, tipo, tamanho, data e o conteúdo num BLOB.
- `DocumentService` na Application valida e guarda; `IDocumentStore` tem a implementação `SqliteDocumentStore` na Infrastructure.
- Máximo de 20 MB por documento, que chega para um plano digitalizado ou uma foto de uma fatura e mantém a base de dados rápida. Ficheiros vazios são recusados.
- Guarda-se só o nome do ficheiro, nunca o caminho de onde veio.
- O utilizador escolhe o ficheiro com o seletor do sistema, que não precisa de permissões de armazenamento.
- Para abrir um documento, a app escreve uma cópia na sua cache e entrega-a a uma app que a saiba mostrar. A cópia anterior é apagada a cada abertura.

## Consequências

- A cópia aberta está em claro na cache privada da app até à abertura seguinte ou até o Android limpar a cache. Só a app e a app escolhida para a mostrar lhe acedem.
- A base de dados cresce com os documentos. Com muitos documentos grandes, a cópia de segurança fica pesada.
- A cópia de segurança própria (fase 4) tem de incluir os documentos; como estão na mesma base de dados, basta copiar o ficheiro.
- As fotos dos dentes (fase 4) podem seguir o mesmo caminho ou passar a ficheiros cifrados, se o tamanho o pedir.

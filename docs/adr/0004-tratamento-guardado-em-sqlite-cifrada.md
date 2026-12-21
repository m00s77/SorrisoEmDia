# 0004: Tratamento guardado em SQLite cifrada

**Estado:** aceite, 21 de dezembro de 2026. A biblioteca mudou no ADR 0007; o formato SQLCipher 4 mantém-se.

## Contexto

A app guarda o tratamento e, mais tarde, contactos e dados da clínica. Tudo fica no telemóvel (ADR 0002) e deve estar cifrado, mesmo que alguém copie os ficheiros da app.

## Decisão

- **Base de dados:** SQLite com SQLCipher (`sqlite-net-sqlcipher`). O ficheiro inteiro é cifrado com AES-256.
- **Chave:** 32 bytes aleatórios, criados na primeira utilização e guardados no `SecureStorage` do MAUI. No Android, este cifra os valores com uma chave do Android Keystore, que nunca sai do equipamento.
- **Formato:** o tratamento é guardado inteiro, como um documento JSON com número de versão, numa tabela de uma só linha. O domínio expõe `ToSnapshot` e `Restore`; o `Restore` volta a verificar as regras.
- **JSON:** gerado em tempo de compilação, para continuar a funcionar quando o Release remove código não usado.

## Consequências

- Não há mapeamento de tabelas nem migrações por coluna. Uma mudança de formato sobe a versão e é convertida no carregamento.
- Os dados não podem ser consultados por SQL campo a campo. Com um só tratamento, não faz falta.
- Se a chave se perder (dados da app apagados pelo sistema), a base de dados deixa de abrir. Fica para a cópia de segurança da fase 4.
- Os testes da base de dados usam o SQLCipher real num ficheiro temporário, e confirmam que o ficheiro não é legível sem a chave.

## Alternativas rejeitadas

- **Tabelas por entidade com ORM:** muito mapeamento para um único agregado pequeno.
- **Cifrar só algumas colunas:** deixa a estrutura e as datas visíveis, e obriga a gerir a cifra campo a campo.

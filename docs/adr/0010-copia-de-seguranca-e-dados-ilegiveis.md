# 0010. Cópia de segurança própria e dados ilegíveis

Estado: aceite

## Contexto

Os dados estão numa base SQLite cifrada. A chave fica no SecureStorage, protegida pelo Android Keystore (ADR 0004 e 0007). A chave do Keystore não sai do telemóvel. Por isso:

- A cópia automática do Android levaria a base de dados para a nuvem, mas sem a chave que a abre. Num telemóvel novo, a base ficaria ilegível.
- No Android 12 ou superior, `allowBackup="false"` já não impede a transferência de um telemóvel para outro (cabo ou Wi-Fi). Só as regras de `dataExtractionRules` a impedem.
- Se a chave se perder (telemóvel reposto, chave apagada), a app não pode mostrar nada. Até agora, o erro repetia-se a cada arranque e não havia saída.

A cópia automática estava fora de questão (dados de saúde, sem nuvem; ADR 0002). Faltava uma forma de mudar de telemóvel.

## Decisão

1. **Nada sai do telemóvel sozinho.** `allowBackup="false"`, `fullBackupContent="false"` e `dataExtractionRules` excluem todos os domínios, tanto da cópia na nuvem como da transferência entre telemóveis.
2. **Dados ilegíveis têm saída.** Quando a base não abre com a chave, o `EncryptedDatabase` lança `UnreadableDatabaseException`. O ecrã principal explica o que aconteceu e oferece "Começar de novo", com confirmação. O ficheiro antigo não é apagado: muda de nome para `.unreadable`, e a app volta à configuração inicial.
3. **Cópia de segurança feita pelo utilizador, com palavra-passe.** Em Definições, Opções: "Criar cópia de segurança" e "Repor uma cópia". Na configuração inicial: "Repor uma cópia de segurança", para quem chega de outro telemóvel.
   - O ficheiro leva a base de dados tal como está, ainda cifrada (tratamento, contactos e documentos), com a chave que a abre. Não há conversão de dados: o que estiver na base vai na cópia.
   - Tudo isso é cifrado com AES-256-GCM. A chave vem da palavra-passe por PBKDF2-HMAC-SHA256, com 600 000 iterações e sal aleatório. O cabeçalho (`SORRISO-BACKUP`, versão do formato, iterações, sal e nonce) é autenticado, por isso qualquer alteração no ficheiro é detetada.
   - A palavra-passe tem pelo menos 8 caracteres e escreve-se duas vezes ao criar. A app não a guarda: sem ela, a cópia não se abre.
   - O utilizador escolhe onde guardar, com o seletor do sistema (pasta do telemóvel, Google Drive, cartão). A app não pede permissões de armazenamento.
   - Ao repor, a base que vem na cópia é primeiro escrita num ficheiro à parte e aberta com a chave da cópia. Só se abrir, e tiver a tabela do tratamento, substitui a base e a chave atuais. Se falhar a meio, a base e a chave antigas são repostas. Palavra-passe errada, ficheiro alheio ou danificado: nada muda no telemóvel.
   - Depois de repor, a app volta ao ecrã principal, que lê os dados de novo e volta a agendar os avisos e o widget.

## Consequências

- Mudar de telemóvel depende de o utilizador ter feito uma cópia e de se lembrar da palavra-passe. A app diz isso ao criar a cópia.
- Uma cópia antiga substitui tudo. Não há junção de dados de dois telemóveis.
- Os avisos e a hora dos avisos (guardados nas preferências) não vão na cópia; ficam como estão no telemóvel novo.
- O formato tem número de versão. Uma cópia de uma versão mais recente da app é recusada com uma mensagem própria.

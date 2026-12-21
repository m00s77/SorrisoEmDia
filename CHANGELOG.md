# Alterações

Versões em [SemVer](https://semver.org/lang/pt-BR/): `ApplicationDisplayVersion` no projeto Mobile. O `ApplicationVersion` é um número inteiro que sobe a cada APK enviado para a Google Play.

## Por publicar

- Elásticos, no aparelho fixo e nos alinhadores (ADR 0012): trocas por dia e elásticos por troca nas definições, e a app desconta-os sozinha. Os recebidos registam-se com duas rodas (saquetas e elásticos por saqueta). Também é possível acertar o stock, pedir mais à clínica por SMS ou email, pausar (até retomar, por alguns dias ou até à próxima consulta) e passar ao nível seguinte quando muda a força. Há aviso uma semana antes de acabarem e outro no dia em que a pausa termina.
- Tocar no stock de alinhadores abre um menu como o dos elásticos: recebi alinhadores, pedir à clínica por SMS ou email (com o número do alinhador atual) e acertar o stock.
- A app fica sempre na vertical, mesmo com o telemóvel rodado.
- O widget deixa de ser proposto no aparelho fixo.

## 0.3.0 (3)

- iOS: a app compila do mesmo projeto e é testada no simulador do iPhone a cada alteração (ADR 0011). Notificações locais, calendário, cópia de segurança e roda de números com os componentes do iOS. Sem widget no iOS, por agora, e sem `.ipa` até haver conta Apple Developer. Sem autorização para notificações no iOS, a app não agenda avisos e não falha ao guardar.
- Cópia de segurança com palavra-passe, em Definições, Opções: guarda o tratamento, os contactos e os documentos num ficheiro cifrado, no sítio que o utilizador escolher. Repõe-se no mesmo sítio ou na configuração inicial de um telemóvel novo. Ver ADR 0010.
- Os dados deixam de poder sair do telemóvel pela cópia automática do Android ou pela transferência entre telemóveis.
- Quando os dados guardados já não se conseguem abrir (chave perdida), a app explica o que aconteceu e oferece "Começar de novo", em vez de repetir o erro.
- Voltar de um seletor de ficheiros já não fecha a folha aberta na configuração inicial.
- Assinatura de produção para a Google Play: a keystore fica fora do repositório (`signing.local.props`, ignorado pelo git) e a palavra-passe numa variável de ambiente. Ver `docs/publicacao.md`.
- Identificador da app fixado em `pt.sorrisoemdia.app`.
- Política de privacidade (`docs/privacidade.md`) e respostas propostas para a segurança dos dados na Google Play.

## 0.2.0 (2)

- Ecrã principal: troca de alinhador, próxima consulta e stock, por esta ordem. No fundo, a versão, que abre o código no GitHub.
- Confirmação antes de registar a troca, numa folha com as cores da app, como a da consulta.
- Tocar no stock soma os alinhadores recebidos.
- Botão `+` na consulta: uma folha que sobe do fundo, com ícones: enviar SMS, enviar email e ligar para a clínica; depois registar a consulta e, com marcação, confirmar ou desmarcar.
- Cores da app no azul do logótipo (`#418EAA`), com os quadros num tom mais escuro; o logótipo substitui o título no ecrã principal.
- Marcação pode ir para o calendário do telemóvel.
- Definições com separadores: Eu, Dentista (com mapa e direções), Tratamento e Opções.
- Pesquisa de clínica no separador Dentista: OpenStreetMap, ou Google Places quando a compilação tem chave. Preenche os campos, que continuam editáveis. A app passa a pedir acesso à internet só para isto.
- Notificações locais de troca, stock e consultas, cada uma com interruptor, e hora à escolha.
- Widget em faixa horizontal, no azul do logótipo, com os dias para a troca em destaque a amarelo e o dente à direita.
- Logótipo novo: "sorriso" com "em dia" por baixo, em Roboto Light, e um dente com um sorriso recortado, sobre `#418EAA`. O dente é também o ícone; o ecrã de arranque mostra o logótipo inteiro.
- Os alinhadores recebidos escolhem-se numa roda, como a da hora, dentro de uma folha igual às outras.
- Botões redondos com ícones cheios a amarelo: roda dentada para as definições e `+` na consulta.
- Campo "Alinhadores já utilizados", na configuração inicial e no separador Tratamento, para quem instala a app a meio do tratamento. As trocas já registadas são renumeradas e o ecrã principal mostra "Alinhador N de total".
- "Início deste alinhador" passa a "Início do ciclo do alinhador".
- Documentos no separador Tratamento (plano, faturas, receitas): anexam-se com o seletor do sistema, ficam cifrados na base de dados, até 20 MB cada, e abrem-se noutra app.
- O primeiro quadro chama-se "Trocar alinhador"; o número do alinhador passou para a linha de baixo.
- Configuração inicial com escolha entre alinhadores e aparelho fixo.
- Base de dados com SQLite3 Multiple Ciphers, compatível com páginas de 16 KB.

## 0.1.0 (1)

- App MAUI mínima, tratamento em SQLite cifrada, configuração inicial e ecrã principal.

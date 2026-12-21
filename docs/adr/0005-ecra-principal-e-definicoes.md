# 0005: Ecrã principal só com o essencial, e definições à parte

**Estado:** aceite, 21 de dezembro de 2026

## Contexto

No passo 3, os acertos do tratamento (stock, dias por alinhador, aviso, data de início) estavam no ecrã principal, por baixo da contagem. O ecrã principal ficava cheio e misturava o que se vê todos os dias com o que se mexe raramente. Faltavam também a escolha entre alinhadores e aparelho fixo, a marcação de consultas e os dados do utilizador e da clínica.

## Decisão

- **Ecrã principal:** três cartões, por esta ordem: próxima consulta, alinhadores em stock e dias para a troca. Com aparelho fixo, só a consulta. Ficam aqui apenas as ações do dia a dia: confirmar a troca, anular a troca de hoje e confirmar que se foi à consulta.
- **Botão `+` na consulta:** abre uma folha com ícones (`MenuSheet`). Primeiro os contactos da clínica: enviar SMS, enviar email (os dois com o pedido de marcação já escrito) e ligar. Depois, separado por uma linha, registar a consulta e, com marcação, confirmar ou desmarcar. A app nunca envia nada sozinha e não pede permissão de SMS. O WhatsApp saiu do menu em 21 de dezembro de 2026, a pedido; o `ContactLauncher` ainda o sabe abrir.
- **Folhas em vez de diálogos:** desde 21 de dezembro de 2026, a confirmação da troca e a roda dos alinhadores recebidos usam folhas iguais à do `+` (`ConfirmSheet`, `NumberSheet`), com as cores da app. Os diálogos do Android ficavam cinzentos e com letra pequena.
- **Definições:** um ecrã à parte, aberto pela roda dentada, com os acertos do tratamento, o intervalo entre consultas, os dados do utilizador (nome, telefone) e os da clínica (nome, morada, dentista, telefone, email).
- **Configuração inicial:** começa pela escolha entre alinhadores e aparelho fixo. Para o aparelho fixo pede a última consulta e, se houver, de quantas em quantas semanas.
- **Consultas sem intervalo fixo:** `AppointmentPlan.IntervalDays` passa a ser opcional. Sem intervalo, a app segue só as marcações registadas e não lembra de marcar. Um tratamento com alinhadores ganha as consultas na primeira marcação.
- **Contactos à parte do tratamento:** `ContactDetails` é guardado na mesma base de dados cifrada, numa tabela própria com o seu JSON e a sua versão. A ligação passa para `EncryptedDatabase`, partilhada pelos dois repositórios.
- **Navegação:** além das rotas raiz `//main` e `//setup`, as páginas `settings` e `appointment` abrem por cima da principal, com seta para voltar.

## Consequências

- O JSON do tratamento continua compatível: um número inteiro lê-se num `int?`.
- O WhatsApp abre pelo esquema `whatsapp://`, sem passar por uma página web. Números com 9 algarismos e sem indicativo são tratados como portugueses (`351`).
- O manifesto declara em `<queries>` o marcador, SMS, email e WhatsApp, porque o Android 11 ou superior só deixa abrir o que estiver declarado.
- Os textos dos menus e do pedido continuam em português, no ViewModel, até entrar o inglês.

## Alternativas rejeitadas

- **Separadores (tabs):** com tão pouco conteúdo, uma roda dentada chega e não tira espaço ao ecrã principal.
- **Contactos dentro do `TreatmentSnapshot`:** mistura dados pessoais com o tratamento, e reiniciar o tratamento apagaria os contactos.

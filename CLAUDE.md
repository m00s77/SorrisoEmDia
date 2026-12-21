# Sorriso em Dia: contexto para o Claude

App móvel para alinhadores dentários e aparelho fixo. É um projeto de portfólio .NET. Responde em português europeu. Código, nomes e comentários em inglês; README e ADR em português.

## Comandos

- `dotnet test tests/SorrisoEmDia.Domain.Tests`
- `dotnet test tests/SorrisoEmDia.Application.Tests`
- `dotnet test tests/SorrisoEmDia.Infrastructure.Tests` (SQLCipher real, num ficheiro temporário)
- `dotnet build src/SorrisoEmDia.Mobile -t:Run` (instala e abre no Android ligado por USB)

## Estado

A fase 1 está feita: domínio, testes xUnit e CI. Os 44 testes da fase 1 passaram com o xUnit real em .NET 11, localmente e no GitHub Actions.

Fase 2:
- Passo 1 (app MAUI mínima): confirmado no Pixel 9.
- Passo 2 (tratamento guardado em SQLite cifrada): compilado e a abrir no Pixel 9.
- Passo 3 (configuração inicial e ecrã principal): compilado e a abrir no Pixel 9.
- Passo 3b (ADR 0005): ecrã principal só com consulta, stock e dias; definições à parte; escolha alinhadores/aparelho fixo; marcações com `+`; dados do utilizador e da clínica. Os 90 testes passam. No Pixel 9 vistos o ecrã principal, o menu `+`, a marcação e as definições. Falta ver no Galaxy A13 e a configuração inicial num telemóvel sem dados.
- O Android avisa que `libe_sqlcipher.so` (arm64) não tem o segmento RELRO alinhado a 16 KB. Resolver antes de publicar.

## Equipamentos

- Android 8.0 (API 26) ou superior. O .NET 11 aceita a partir do 7.0, mas o 8.0 simplifica notificações e widget.
- Testar no Pixel 9 e num Samsung Galaxy A13, que tem de funcionar.
- APK com ARM de 64 e 32 bits (`android-arm64`, `android-arm`) e `android-x64` para o emulador. O .NET 11 já não suporta `android-x86`.
- Samsung costuma suspender apps em segundo plano: ter isto em conta nas notificações.

## Âmbito da versão 1

- Foco na troca do alinhador e nas consultas. Horas de uso e pausas diárias ficam de fora.
- Duração por alinhador configurável. É possível começar a meio do tratamento, trocar mais cedo ou mais tarde, anular uma troca e corrigir a data.
- Notificação no último dia e todos os dias até confirmar. Hora à escolha e opção de adiar.
- Aviso de stock no último alinhador, configurável para o penúltimo ou antes.
- Pedido de alinhadores: abre SMS, WhatsApp ou email já preenchido. É o utilizador que envia. Não pedir permissão de SMS.
- Perfil (nome, morada, telefone, email) e clínica (telefone, email, dentista), só no telemóvel.
- Fotos opcionais, na pasta privada da app e fora da galeria. Lembrete mensal que se pode desligar.
- Widget Android minimalista. A app propõe fixá-lo (`RequestPinAppWidget`) e o utilizador aceita.
- Português e inglês, textos grandes e leitor de ecrã.

Fora da versão 1: conta, servidor, sincronização, elásticos, contenção, iOS e app para Wear OS.

## Arquitetura

Clean Architecture leve com MVVM: `Domain`, `Application`, `Infrastructure`, `Mobile` (MAUI; não se chama `App` para não chocar com a classe `App`). As decisões estão em `docs/adr`; acrescenta um ADR para cada decisão relevante.

- `Domain` não depende de nada. A data atual entra sempre por parâmetro; nunca usar `DateTime.Now` no domínio.
- `IReminderPlan` é o contrato de cada lembrete. Um lembrete novo é uma classe nova.
- `Alert` não tem texto: a interface traduz.
- Os erros de regra usam `DomainException` com `DomainError`.
- Não usar MediatR, repositórios genéricos nem microserviços.
- Dentro de `SorrisoEmDia.*`, `Application` é o namespace do projeto. Para a classe do MAUI, escrever `Microsoft.Maui.Controls.Application`.
- Ecrãs em MVVM simples: `ObservableObject` e `PageViewModel` próprios, sem toolkit. Navegação por Shell: rotas raiz `//main` e `//setup`, e `settings` e `appointment` por cima da principal (ver `Routes`).
- O ecrã principal mostra só consulta, stock e dias para a troca. Acertos e contactos ficam nas definições.
- Cada ação do ecrã passa pelo `TreatmentService` (ou `ContactsService`), que carrega, aplica uma regra e guarda. Se a regra recusa, nada é guardado.
- Os contactos (`ContactDetails`) guardam-se à parte do tratamento, numa tabela própria da mesma base cifrada (`EncryptedDatabase`).
- Não usar `x:DataType="{x:Null}"`: o gerador de XAML do .NET 11 recusa-o. `DatePicker.Date` e `TimePicker.Time` já são anuláveis.
- Textos só em português por agora. Ficam no ViewModel e em `ErrorMessages`, para passar a recursos quando entrar o inglês.
- O tratamento guarda-se inteiro como JSON (`TreatmentSnapshot`) numa só linha da base de dados. Ver ADR 0004.

## Decisões para as próximas fases

- Android primeiro, depois Huawei. Por isso, nada de serviços Google (Firebase): só notificações locais.
- SQLite cifrada com SQLCipher, com a chave protegida pelo Android Keystore. Fotos também cifradas.
- Desligar a cópia automática do Android. Cópia de segurança própria, em ficheiro protegido por palavra-passe.
- O widget recebe só dias e stock, nunca dados pessoais.
- Sem SDK de publicidade ou de estatísticas.
- A app lembra o plano do dentista. Não recomenda durações nem avalia o tratamento.
- Lançamento gratuito. Identificador Android por decidir; não pode mudar depois de publicar.
- O repositório é público: nunca incluir chaves de assinatura, palavras-passe ou dados pessoais.

## Próximo passo: fase 2

4. Agendar as notificações do `NotificationPlanner`, pedir autorização no Android 13 ou superior e reagendar após reiniciar.
5. Renovar o plano de notificações antes de acabarem os 30 dias.
6. Alargar o CI para gerar o APK.

Fase 3: perfil, clínica e pedido. Fase 4: widget, fotos e cópia de segurança. Depois: teste fechado na Google Play (12 testadores durante 14 dias).

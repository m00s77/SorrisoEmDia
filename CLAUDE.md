# Sorriso em Dia: contexto para o Claude

App móvel para alinhadores dentários e aparelho fixo. É um projeto de portfólio .NET. Responde em português europeu. Código, nomes e comentários em inglês; README e ADR em português.

## Comandos

- `dotnet test tests/SorrisoEmDia.Domain.Tests`
- `dotnet test tests/SorrisoEmDia.Application.Tests`
- `dotnet test tests/SorrisoEmDia.Infrastructure.Tests` (SQLite3 Multiple Ciphers real, no formato SQLCipher 4, num ficheiro temporário)
- `dotnet build src/SorrisoEmDia.Mobile -t:Run` (instala e abre no Android ligado por USB)
- `dotnet build src/SorrisoEmDia.Mobile -p:MobilePlatform=ios` (iOS; no Windows só confirma o C#, a app completa compila no Mac do workflow `ios.yml`)
- `dotnet publish src/SorrisoEmDia.Mobile -f net11.0-android -c Release -o publish` (AAB para a Google Play; assinatura em `docs/publicacao.md`)

## Estado

A fase 1 está feita: domínio, testes xUnit e CI. Os 44 testes da fase 1 passaram com o xUnit real em .NET 11, localmente e no GitHub Actions.

Fase 2:
- Passo 1 (app MAUI mínima): confirmado no Pixel 9.
- Passo 2 (tratamento guardado em SQLite cifrada): compilado e a abrir no Pixel 9.
- Passo 3 (configuração inicial e ecrã principal): compilado e a abrir no Pixel 9.
- Passo 3b (ADR 0005): ecrã principal e definições separados, escolha alinhadores/aparelho fixo, marcações com `+`, contactos.
- Elásticos (ADR 0012): stock descontado pelo plano (trocas por dia × elásticos por troca), níveis, pausa e pedido à clínica. Testado no emulador numa cópia da app; falta o Pixel 9 e o Galaxy A13. A app fica só na vertical.
- Versão 0.3.0: produção (ADR 0010) e iOS no simulador (ADR 0011). Release no GitHub com o APK assinado com a chave de depuração.
- Versão 0.2.0 (ADR 0006 e 0007): ecrã principal com troca, consulta (`+` em baixo à direita) e stock (tocar soma os recebidos), confirmação da troca, versão e link no fundo; definições com separadores Eu, Dentista, Tratamento e Opções; notificações locais por tipo; marcação para o calendário; widget da troca; SQLite3 Multiple Ciphers (corrige o aviso de 16 KB). Os testes passam. Instalado no Pixel 9: aviso de 16 KB desaparecido, dados antigos abertos, alarmes agendados.
- Por confirmar: notificação a aparecer de facto, widget no ecrã principal, calendário e definições com separadores no Pixel 9; tudo no Galaxy A13. A configuração inicial num telemóvel sem dados já foi vista na cópia de teste.
- Documentos no separador Tratamento (ADR 0009): cifrados na base de dados, até 20 MB. Anexar e apagar ainda por experimentar no telemóvel.
- Produção (ADR 0010): cópia automática e transferência entre telemóveis desligadas; "Começar de novo" quando a base não abre com a chave; cópia de segurança com palavra-passe (Opções, e repor na configuração inicial). Testado no Pixel 9 numa cópia da app (`pt.sorrisoemdia.apptest`): criar, palavra-passe errada, repor numa instalação nova e por cima de dados. 129 testes.
- Pesquisa de clínica no separador Dentista (ADR 0008): OpenStreetMap, ou Google Places quando há chave em `secrets.local.props` (ignorado pelo git). Testada no Pixel 9 com OpenStreetMap; o Google ainda não, por falta de chave. A app pede INTERNET só para isto.

## Equipamentos

- Android 8.0 (API 26) ou superior. O .NET 11 aceita a partir do 7.0, mas o 8.0 simplifica notificações e widget.
- Testar no Pixel 9 e num Samsung Galaxy A13, que tem de funcionar.
- APK com ARM de 64 e 32 bits (`android-arm64`, `android-arm`) e `android-x64` para o emulador. O .NET 11 já não suporta `android-x86`.
- Samsung costuma suspender apps em segundo plano: ter isto em conta nas notificações.

## Âmbito da versão 1

- Foco na troca do alinhador e nas consultas. Horas de uso e pausas diárias ficam de fora.
- Duração por alinhador configurável. É possível começar a meio do tratamento (campo "Alinhadores já utilizados", também nas definições), trocar mais cedo ou mais tarde, anular uma troca e corrigir a data.
- Notificação no último dia e todos os dias até confirmar. Hora à escolha e opção de adiar.
- Aviso de stock no último alinhador, configurável para o penúltimo ou antes.
- Pedido de alinhadores: abre SMS, WhatsApp ou email já preenchido. É o utilizador que envia. Não pedir permissão de SMS.
- Perfil (nome, morada, telefone, email) e clínica (telefone, email, dentista), só no telemóvel.
- Fotos opcionais, na pasta privada da app e fora da galeria. Lembrete mensal que se pode desligar.
- Widget Android minimalista. A app propõe fixá-lo (`RequestPinAppWidget`) e o utilizador aceita.
- Português e inglês, textos grandes e leitor de ecrã.

Lembrar cada troca de elásticos fica de fora: a app só conta o stock pelo plano.

Fora da versão 1: conta, servidor, sincronização, contenção, widget no iOS e app para Wear OS. O iOS compila do mesmo projeto e é testado no simulador (ADR 0011); falta conta Apple para o `.ipa`.

## Arquitetura

Clean Architecture leve com MVVM: `Domain`, `Application`, `Infrastructure`, `Mobile` (MAUI; não se chama `App` para não chocar com a classe `App`). As decisões estão em `docs/adr`; acrescenta um ADR para cada decisão relevante.

- `Domain` não depende de nada. A data atual entra sempre por parâmetro; nunca usar `DateTime.Now` no domínio.
- `IReminderPlan` é o contrato de cada lembrete. Um lembrete novo é uma classe nova.
- `Alert` não tem texto: a interface traduz.
- Os erros de regra usam `DomainException` com `DomainError`.
- Não usar MediatR, repositórios genéricos nem microserviços.
- Dentro de `SorrisoEmDia.*`, `Application` é o namespace do projeto. Para a classe do MAUI, escrever `Microsoft.Maui.Controls.Application`.
- Ecrãs em MVVM simples: `ObservableObject` e `PageViewModel` próprios, sem toolkit. Navegação por Shell: rotas raiz `//main` e `//setup`, e `settings` e `appointment` por cima da principal (ver `Routes`).
- Cores em `App.xaml`: fundo `#418EAA` (azul do logótipo) e quadros `#2A6F88`, para o texto ter contraste. Menus, confirmações e a roda de números são folhas que sobem do fundo (`Sheets/`: `MenuSheet`, `ConfirmSheet`, `NumberSheet`, `BagsSheet`), nunca `DisplayAlert` nem diálogos do Android. Ícones em SVG em `Resources/Images`; os botões redondos usam o estilo `IconButton` com ícone cheio a amarelo.
- O ecrã principal mostra só consulta, stock e dias para a troca. Acertos e contactos ficam nas definições.
- Cada ação do ecrã passa pelo `TreatmentService` (ou `ContactsService`), que carrega, aplica uma regra e guarda. Se a regra recusa, nada é guardado.
- Versões: `ApplicationDisplayVersion` (SemVer) e `ApplicationVersion` (inteiro, sobe a cada APK para a Google Play) no `SorrisoEmDia.Mobile.csproj`. Atualizar o `CHANGELOG.md` a cada versão.
- Código de cada plataforma fica em `Platforms/Android` e `Platforms/iOS`, por trás de interfaces em `Services` (`ICalendarLauncher`, `ITreatmentWidget`, `INotificationScheduler`, `INotificationPermission`, `IBackupFileSaver`), registadas por plataforma no `MauiProgram`. Ver ADR 0011.
- Recetores e widget têm nomes Java fixos (`pt.sorrisoemdia.app.*`). Não os mudar: um widget já colocado deixaria de funcionar.
- Os contactos (`ContactDetails`) guardam-se à parte do tratamento, numa tabela própria da mesma base cifrada (`EncryptedDatabase`). Os documentos também, uma linha por ficheiro (`SqliteDocumentStore`).
- Não usar `x:DataType="{x:Null}"`: o gerador de XAML do .NET 11 recusa-o. `DatePicker.Date` e `TimePicker.Time` já são anuláveis.
- Logótipo, ícone, ecrã de arranque (logótipo inteiro, 150x46 dp para caber no círculo do Android 12+) e dente do widget saem de `tools/logo.py` (fundo `#418EAA`, letra Roboto Light em contornos guardados em `tools/wordmark.txt`). Para os mudar, editar o script e correr `python tools/logo.py`; não editar os ficheiros gerados. Não copiar marcas de outras empresas (por exemplo, o dente do smiller).
- Textos só em português por agora. Ficam no ViewModel e em `ErrorMessages`, para passar a recursos quando entrar o inglês.
- O tratamento guarda-se inteiro como JSON (`TreatmentSnapshot`) numa só linha da base de dados. Ver ADR 0004.

## Decisões para as próximas fases

- Android primeiro, depois Huawei. Por isso, nada de serviços Google (Firebase): só notificações locais.
- SQLite cifrada no formato SQLCipher 4, com SQLite3 Multiple Ciphers (ADR 0007) e a chave protegida pelo Android Keystore. Fotos também cifradas.
- Cópia automática do Android desligada. Cópia de segurança própria, em ficheiro protegido por palavra-passe (feito, ADR 0010). Fotos, quando existirem, têm de ir na base ou na cópia.
- Para testar o que apaga ou substitui dados, usar uma cópia da app: `-p:ApplicationId=pt.sorrisoemdia.apptest -p:ApplicationTitle="Sorriso Teste"`, e desinstalá-la no fim. Nunca nos dados reais do telemóvel.
- O widget recebe só dias e stock, nunca dados pessoais.
- Sem SDK de publicidade ou de estatísticas.
- A app lembra o plano do dentista. Não recomenda durações nem avalia o tratamento.
- Lançamento gratuito. Identificador Android: `pt.sorrisoemdia.app` (decidido; não pode mudar depois de publicar). Política de privacidade em `docs/privacidade.md` e respostas para a Play Console em `docs/google-play-seguranca-dos-dados.md`.
- O repositório é público: nunca incluir chaves de assinatura, palavras-passe, chaves de API ou dados pessoais. A keystore de envio fica fora do repositório (`signing.local.props`, ignorado) e a palavra-passe em `SORRISO_SIGNING_PASSWORD`.

## Próximo passo: fase 2

4. ~~Agendar as notificações, pedir autorização e reagendar após reiniciar~~ (feito na 0.2.0).
5. ~~Renovar o plano de notificações antes de acabarem os 30 dias~~ (feito na 0.2.0).
6. Alargar o CI para gerar o APK.
7. Adiar uma notificação.

Fase 3: pedido de alinhadores (perfil, clínica e pedido de marcação já existem). Fase 4: fotos e cópia de segurança (o widget já existe). Depois: teste fechado na Google Play (12 testadores durante 14 dias).

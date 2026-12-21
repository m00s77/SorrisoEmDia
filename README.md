<p align="center">
  <img src="docs/logo.svg" alt="Sorriso em dia" width="360">
</p>

<p align="center">
  <a href="https://github.com/m00s77/SorrisoEmDia/releases/latest"><img src="https://img.shields.io/github/v/release/m00s77/SorrisoEmDia?label=vers%C3%A3o" alt="Última versão"></a>
  <a href="https://github.com/m00s77/SorrisoEmDia/actions/workflows/ci.yml"><img src="https://github.com/m00s77/SorrisoEmDia/actions/workflows/ci.yml/badge.svg" alt="Testes"></a>
  <a href="https://github.com/m00s77/SorrisoEmDia/actions/workflows/ios.yml"><img src="https://github.com/m00s77/SorrisoEmDia/actions/workflows/ios.yml/badge.svg" alt="iOS no simulador"></a>
  <img src="https://img.shields.io/badge/.NET%20MAUI-11-512BD4" alt=".NET MAUI 11">
  <img src="https://img.shields.io/badge/Android-8.0%2B-3DDC84" alt="Android 8.0 ou superior">
  <img src="https://img.shields.io/badge/iOS-16%2B-lightgrey" alt="iOS 16 ou superior">
</p>

# Sorriso em Dia

App móvel para quem está em tratamento ortodôntico, com **alinhadores dentários** ou **aparelho fixo**. Na configuração inicial escolhe-se o tipo de tratamento, e o ecrã principal mostra só o que importa a cada um:

- **Alinhadores:** quando trocar de alinhador, quantos tem em casa e quando ir à consulta.
- **Aparelho fixo:** quando marcar e ir à consulta de ajuste.
- **Elásticos**, em qualquer dos dois: quantos restam e quando pedir mais, antes de acabarem.

Os dados ficam só no telemóvel, numa base de dados cifrada. Não há conta, servidor, publicidade nem estatísticas. A app lembra o plano dado pelo dentista; não dá conselhos clínicos.

É uma app **.NET MAUI 11**, escrita em C#, com um só projeto para Android e iOS. É também um projeto de portfólio: regras de negócio separadas da interface, testes automáticos e decisões registadas em ADR.

<p align="center">
  <img src="docs/capturas/principal.png" alt="Ecrã principal: dias para a troca, próxima consulta e stock" width="200">
  <img src="docs/capturas/stock.png" alt="Folha para somar os alinhadores recebidos" width="200">
  <img src="docs/capturas/dentista.png" alt="Separador Dentista com a clínica" width="200">
  <img src="docs/capturas/opcoes.png" alt="Separador Opções com avisos, widget e cópia de segurança" width="200">
</p>

<p align="center"><sub>Alinhadores: capturas da versão 0.3.0 no Android, com dados fictícios.</sub></p>

<p align="center">
  <img src="docs/capturas/aparelho.png" alt="Ecrã principal com aparelho fixo: próxima consulta e elásticos" width="200">
  <img src="docs/capturas/aparelho-elasticos.png" alt="Menu dos elásticos: recebi, pedir, acertar, pausar e passar ao nível seguinte" width="200">
</p>

<p align="center"><sub>Aparelho fixo com elásticos, no Android.</sub></p>

## Descarregar

### Android

Na [última release](https://github.com/m00s77/SorrisoEmDia/releases/latest), descarregue o ficheiro `.apk` no telemóvel e abra-o. O Android pede para permitir a instalação a partir do navegador ou da app de ficheiros.

- Android 8.0 ou superior, de 32 ou 64 bits.
- O APK das releases é assinado com uma chave de teste. Quando a app chegar à Google Play, será preciso desinstalar esta versão antes de instalar a da loja. Faça antes uma cópia de segurança (Definições, Opções) para não perder os dados.

### iOS

A app também está apta para iOS: compila do mesmo projeto e, a cada alteração, é instalada e testada no simulador do iPhone ([workflow iOS](https://github.com/m00s77/SorrisoEmDia/actions/workflows/ios.yml)). Ainda não há `.ipa` nas releases: instalar num iPhone exige uma assinatura com conta Apple Developer. No iOS não há widget.

<p align="center">
  <img src="docs/capturas/ios-configuracao.png" alt="Configuração inicial no simulador do iPhone" width="200">
</p>

## O que faz

### Alinhadores

- **Troca do alinhador**: dias que faltam, confirmação da troca, anular e corrigir datas. Duração de cada alinhador à escolha, e pode começar a meio do tratamento.
- **Stock de alinhadores**: avisa quando está a acabar. Tocar no quadro permite somar os recebidos, pedir os próximos à clínica ou acertar a contagem.
- **Widget** no Android com os dias para a troca.

### Aparelho fixo

- **Consultas de ajuste** a cada tantas semanas: a app lembra quando marcar, duas semanas antes da data prevista.

### Para os dois

- **Elásticos**: trocas por dia e elásticos por troca, como o ortodontista indicou; a app desconta-os sozinha. Saquetas recebidas, níveis de força, pausa (até retomar, por alguns dias ou até à próxima consulta) e pedido à clínica.
- **Consultas**: pedir marcação por SMS ou email já preenchidos, ou ligar para a clínica; registar, pôr no calendário e confirmar.
- **Avisos** locais à hora escolhida, também depois de reiniciar o telemóvel.
- **Dentista**: contactos da clínica, pesquisa no OpenStreetMap, mapa e direções.
- **Documentos**: plano, faturas e receitas guardados cifrados.
- **Cópia de segurança** num ficheiro protegido por palavra-passe, para mudar de telemóvel.

## Tecnologia

- **.NET 11 e .NET MAUI 11**, em C#, com um só projeto para Android e iOS. O código de cada plataforma (notificações, widget, calendário) fica em `Platforms/` e entra por interfaces.
- **Clean Architecture leve com MVVM**: domínio sem dependências, casos de uso, infraestrutura e interface separados.
- **SQLite3 Multiple Ciphers**, no formato SQLCipher 4, com a chave protegida pelo Android Keystore.
- **Notificações locais**, sem Firebase nem outros serviços Google.
- **xUnit** para os testes; **GitHub Actions** corre-os a cada alteração e testa a app no simulador do iPhone.

Política de privacidade: [docs/privacidade.md](docs/privacidade.md).

## Estado

- [x] **Fase 1:** regras de trocas, consultas, stock e notificações, com testes e CI
- [x] **Fase 2:** app .NET MAUI: configuração inicial, ecrã principal, definições, marcações, notificações locais, widget e SQLite cifrada
- [x] **Produção:** cópia de segurança, assinatura para a Google Play, política de privacidade, iOS no simulador
- [x] **Elásticos** para alinhadores e aparelho fixo
- [x] **Fase 3:** pedido de alinhadores por mensagem ou email
- [ ] **Fase 4:** fotos privadas
- [ ] **Lojas:** teste fechado na Google Play; App Store quando houver conta Apple

## Correr os testes

Requer o [SDK .NET 11](https://dotnet.microsoft.com/download).

```
dotnet test tests/SorrisoEmDia.Domain.Tests
dotnet test tests/SorrisoEmDia.Application.Tests
dotnet test tests/SorrisoEmDia.Infrastructure.Tests
```

## Compilar a app

**Android.** Requer a workload `maui-android` e um telemóvel ligado por USB, com a depuração USB ativa:

```
dotnet build src/SorrisoEmDia.Mobile -t:Run
```

Para a Google Play, ver [docs/publicacao.md](docs/publicacao.md).

**iOS.** Requer um Mac com o Xcode e a workload `maui-ios`:

```
dotnet build src/SorrisoEmDia.Mobile -p:MobilePlatform=ios -p:RuntimeIdentifier=iossimulator-arm64
```

A pesquisa de clínica usa o OpenStreetMap. Para usar o Google Places, copie `src/SorrisoEmDia.Mobile/secrets.local.props.example` para `secrets.local.props` (ignorado pelo git) e escreva a chave. Ver o [ADR 0008](docs/adr/0008-pesquisa-de-clinica.md).

## Estrutura

```
src/SorrisoEmDia.Domain          regras de negócio, sem dependências
src/SorrisoEmDia.Application     casos de uso, usados pelos ecrãs
src/SorrisoEmDia.Infrastructure  base de dados cifrada (formato SQLCipher 4) e pesquisa de clínica
src/SorrisoEmDia.Mobile          app .NET MAUI 11 para Android e iOS (Platforms/Android, Platforms/iOS)
tests/                           testes xUnit de cada projeto
docs/adr                         decisões de arquitetura
```

| Classe | Responsabilidade |
| --- | --- |
| `Treatment` | Junta os lembretes de um tratamento |
| `IReminderPlan` | Contrato comum a qualquer lembrete |
| `AlignerChangePlan` | Dias do alinhador atual, troca, anulação e stock |
| `AppointmentPlan` | Marcar, ir e confirmar consultas |
| `Supply` | Quantidade em casa e limite de aviso |
| `ElasticsPlan` | Stock de elásticos descontado pelo plano, níveis e pausa |
| `NotificationPlanner` | Converte os alertas em notificações com data e hora |
| `TreatmentService` | Ações dos ecrãs: configurar, trocar, anular, acertar e marcar consultas |
| `ContactsService` | Dados do utilizador e da clínica |
| `NotificationService` | Planeia as notificações locais, segundo as opções do utilizador |
| `EncryptedDatabase` | Ligação à base de dados cifrada, partilhada pelos repositórios |
| `SqliteTreatmentRepository` | Guarda o tratamento na base de dados cifrada |
| `SqliteContactsRepository` | Guarda os contactos, à parte do tratamento |
| `DocumentService` | Documentos do tratamento, cifrados na base de dados |
| `BackupService` | Cria e repõe a cópia de segurança protegida por palavra-passe |

## Decisões

- [0001: Tratamento como lista de lembretes](docs/adr/0001-tratamento-como-lista-de-lembretes.md)
- [0002: Dados só no telemóvel](docs/adr/0002-dados-so-no-telemovel.md)
- [0003: Notificações calculadas a partir das datas](docs/adr/0003-notificacoes-calculadas.md)
- [0004: Tratamento guardado em SQLite cifrada](docs/adr/0004-tratamento-guardado-em-sqlite-cifrada.md)
- [0005: Ecrã principal só com o essencial, e definições à parte](docs/adr/0005-ecra-principal-e-definicoes.md)
- [0006: Notificações locais, widget e calendário](docs/adr/0006-notificacoes-locais-widget-e-calendario.md)
- [0007: SQLite3 Multiple Ciphers em vez de bundle_e_sqlcipher](docs/adr/0007-sqlite3-multiple-ciphers.md)
- [0008: Pesquisa de clínica com OpenStreetMap e Google Places opcional](docs/adr/0008-pesquisa-de-clinica.md)
- [0009: Documentos do tratamento guardados na base de dados cifrada](docs/adr/0009-documentos-do-tratamento.md)
- [0010: Cópia de segurança própria e dados ilegíveis](docs/adr/0010-copia-de-seguranca-e-dados-ilegiveis.md)
- [0011: iOS a partir do mesmo projeto, testado no simulador](docs/adr/0011-ios.md)
- [0012: Stock de elásticos, descontado pelo plano do ortodontista](docs/adr/0012-elasticos.md)

## Versões

A versão está no `SorrisoEmDia.Mobile.csproj`: `ApplicationDisplayVersion` (SemVer, a que o utilizador vê) e `ApplicationVersion` (número inteiro, sobe a cada APK enviado para a Google Play). A app mostra as duas no fundo do ecrã principal. As alterações de cada versão estão no [CHANGELOG](CHANGELOG.md).

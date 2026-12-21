# Sorriso em Dia

![Sorriso em dia](docs/logo.svg)

App para quem usa alinhadores dentários ou aparelho fixo. Avisa quando trocar, quando ir à consulta e quando pedir mais alinhadores, antes de acabarem.

Os dados ficam só no telemóvel. Não há conta nem servidor. A app lembra o plano dado pelo dentista; não dá conselhos clínicos.

## Estado

- [x] **Fase 1:** regras de trocas, consultas, stock e notificações, com testes e CI
- [ ] **Fase 2:** app .NET MAUI para Android: configuração inicial, ecrã principal, definições, marcações, notificações locais, widget e SQLite cifrada feitos; falta o APK no CI
- [ ] **Fase 3:** perfil, clínica e pedido de alinhadores por mensagem ou email
- [ ] **Fase 4:** widget, fotos privadas e cópia de segurança

## Correr os testes

Requer o [SDK .NET 11](https://dotnet.microsoft.com/download).

```
dotnet test tests/SorrisoEmDia.Domain.Tests
dotnet test tests/SorrisoEmDia.Application.Tests
dotnet test tests/SorrisoEmDia.Infrastructure.Tests
```

## Instalar no telemóvel

Requer a workload `maui-android` e um Android 8 ou superior, de 32 ou 64 bits, ligado por USB, com a depuração USB ativa.

```
dotnet build src/SorrisoEmDia.Mobile -t:Run
```

A pesquisa de clínica usa o OpenStreetMap. Para usar o Google Places, copie `src/SorrisoEmDia.Mobile/secrets.local.props.example` para `secrets.local.props` (ignorado pelo git) e escreva a chave. Ver o [ADR 0008](docs/adr/0008-pesquisa-de-clinica.md).

## Estrutura

```
src/SorrisoEmDia.Domain          regras de negócio, sem dependências
src/SorrisoEmDia.Application     casos de uso, usados pelos ecrãs
src/SorrisoEmDia.Infrastructure  base de dados cifrada (formato SQLCipher 4) e pesquisa de clínica
src/SorrisoEmDia.Mobile          app .NET MAUI para Android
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
| `NotificationPlanner` | Converte os alertas em notificações com data e hora |
| `TreatmentService` | Ações dos ecrãs: configurar, trocar, anular, acertar e marcar consultas |
| `ContactsService` | Dados do utilizador e da clínica |
| `NotificationService` | Planeia as notificações locais, segundo as opções do utilizador |
| `EncryptedDatabase` | Ligação à base de dados cifrada, partilhada pelos repositórios |
| `SqliteTreatmentRepository` | Guarda o tratamento na base de dados cifrada |
| `SqliteContactsRepository` | Guarda os contactos, à parte do tratamento |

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

## Versões

A versão está no `SorrisoEmDia.Mobile.csproj`: `ApplicationDisplayVersion` (SemVer, a que o utilizador vê) e `ApplicationVersion` (número inteiro, sobe a cada APK enviado para a Google Play). A app mostra as duas no fundo do ecrã principal. As alterações de cada versão estão no [CHANGELOG](CHANGELOG.md).

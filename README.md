# Sorriso em Dia

App para quem usa alinhadores dentários ou aparelho fixo. Avisa quando trocar, quando ir à consulta e quando pedir mais alinhadores, antes de acabarem.

Os dados ficam só no telemóvel. Não há conta nem servidor. A app lembra o plano dado pelo dentista; não dá conselhos clínicos.

## Estado

- [x] **Fase 1:** regras de trocas, consultas, stock e notificações, com testes e CI
- [ ] **Fase 2:** app .NET MAUI para Android: configuração inicial (alinhadores ou aparelho fixo), ecrã principal, definições, marcações e SQLite cifrada feitos; faltam as notificações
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

## Estrutura

```
src/SorrisoEmDia.Domain          regras de negócio, sem dependências
src/SorrisoEmDia.Application     casos de uso, usados pelos ecrãs
src/SorrisoEmDia.Infrastructure  base de dados SQLCipher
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
| `EncryptedDatabase` | Ligação à base de dados cifrada, partilhada pelos repositórios |
| `SqliteTreatmentRepository` | Guarda o tratamento na base de dados cifrada |
| `SqliteContactsRepository` | Guarda os contactos, à parte do tratamento |

## Decisões

- [0001: Tratamento como lista de lembretes](docs/adr/0001-tratamento-como-lista-de-lembretes.md)
- [0002: Dados só no telemóvel](docs/adr/0002-dados-so-no-telemovel.md)
- [0003: Notificações calculadas a partir das datas](docs/adr/0003-notificacoes-calculadas.md)
- [0004: Tratamento guardado em SQLite cifrada](docs/adr/0004-tratamento-guardado-em-sqlite-cifrada.md)
- [0005: Ecrã principal só com o essencial, e definições à parte](docs/adr/0005-ecra-principal-e-definicoes.md)

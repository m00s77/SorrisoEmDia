# Sorriso em Dia: contexto para o Claude

App móvel para alinhadores dentários e aparelho fixo. É um projeto de portfólio .NET. Responde em português europeu. Código, nomes e comentários em inglês; README e ADR em português.

## Comandos

- `dotnet build`
- `dotnet test` (44 casos; requer SDK .NET 11)

## Estado

A fase 1 está feita: domínio, testes xUnit e CI. Os testes só correram em .NET 10 com um substituto do xUnit. **Antes de avançar, confirma que `dotnet test` passa com o xUnit real em .NET 11.**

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

Clean Architecture leve com MVVM: `Domain`, `Application`, `Infrastructure`, `App` (MAUI). As decisões estão em `docs/adr`; acrescenta um ADR para cada decisão relevante.

- `Domain` não depende de nada. A data atual entra sempre por parâmetro; nunca usar `DateTime.Now` no domínio.
- `IReminderPlan` é o contrato de cada lembrete. Um lembrete novo é uma classe nova.
- `Alert` não tem texto: a interface traduz.
- Os erros de regra usam `DomainException` com `DomainError`.
- Não usar MediatR, repositórios genéricos nem microserviços.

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

1. Guardar e recuperar um `Treatment` (o domínio ainda não tem forma de ser reconstruído a partir da base de dados).
2. Projetos `Application`, `Infrastructure` e `App` em MAUI.
3. Configuração inicial e ecrã principal com contagem, stock e botão de troca.
4. Agendar as notificações do `NotificationPlanner`, pedir autorização no Android 13 ou superior e reagendar após reiniciar.
5. Renovar o plano de notificações antes de acabarem os 30 dias.
6. Alargar o CI para gerar o APK.

Fase 3: perfil, clínica e pedido. Fase 4: widget, fotos e cópia de segurança. Depois: teste fechado na Google Play (12 testadores durante 14 dias).

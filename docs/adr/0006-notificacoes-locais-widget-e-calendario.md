# 0006: Notificações locais, widget e calendário

**Estado:** aceite, 21 de dezembro de 2026

## Contexto

Os avisos de troca, stock e consulta têm de chegar com a app fechada. O projeto não usa serviços Google (Huawei vem a seguir) nem servidor. O utilizador também quer ver os dias para a troca no ecrã principal do telemóvel e pôr as consultas no calendário.

## Decisão

- **Notificações:** o `NotificationService` (Application) pede ao `NotificationPlanner` os avisos dos próximos 30 dias, tira os tipos que o utilizador desligou e entrega-os a um `INotificationScheduler`. No Android, o `AndroidNotificationScheduler` agenda cada um no `AlarmManager` (`SetAndAllowWhileIdle`, sem permissão de alarmes exatos), e o `ReminderReceiver` mostra a notificação.
- **Quando se planeia outra vez:** depois de cada alteração guardada (`SyncingTreatmentRepository`), sempre que a app abre, depois de reiniciar o telemóvel, atualizar a app ou mudar a hora (`RescheduleReceiver`), e por um alarme próprio ao fim de 23 dias, antes de acabar o plano.
- **O alarme leva só o tipo e a data.** O texto é escrito ao mostrar (`AlertTexts`), por isso nada de pessoal fica fora da base de dados cifrada.
- **Opções:** troca, stock e consultas ligam e desligam à parte, com uma hora para todos. Ficam nas preferências da app, porque não são dados pessoais.
- **Autorização:** no Android 13 ou superior, a app pede-a uma vez, depois da configuração inicial. Se estiver recusada, o separador Opções diz isso e abre as definições do telemóvel.
- **Widget:** só os dias para a troca, o número do alinhador e o estado. Tocar nele abre a app. Guarda a data da troca nas preferências e conta os dias de cada vez que se redesenha: depois de cada alteração, com cada lembrete e de hora a hora. A app propõe fixá-lo com `RequestPinAppWidget`.
- **Calendário:** ao registar uma marcação, a app abre o ecrã de novo evento do calendário do telemóvel (`ACTION_INSERT`), já preenchido. É o utilizador que guarda, no calendário que escolher (Google Calendar, Samsung, etc.). Não pede permissão de calendário nem acesso à conta Google.
- **Nomes Java fixos** para os recetores e o widget (`pt.sorrisoemdia.app.*`): um widget já colocado no ecrã principal deixaria de funcionar se o nome gerado mudasse.

## Consequências

- Os alarmes não são exatos: o Android pode atrasá-los até cerca de uma hora para poupar bateria. Para um lembrete diário chega.
- Na Samsung, a otimização de bateria pode atrasar ainda mais. Falta confirmar no Galaxy A13.
- Adiar uma notificação ainda não existe.
- O widget pode mostrar o dia anterior até uma hora depois da meia-noite.

## Alternativas rejeitadas

- **Firebase Cloud Messaging:** precisa de servidor e de serviços Google.
- **Plugin de notificações de terceiros:** pouco código poupado, e mais uma dependência a acompanhar a cada versão do .NET.
- **Alarmes exatos:** exigem a permissão `SCHEDULE_EXACT_ALARM`, que a Google Play só aceita em apps de alarme e calendário.
- **Escrever no calendário diretamente (`WRITE_CALENDAR`):** permissão sensível, para algo que o utilizador confirma num toque.

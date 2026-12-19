# 0003: Notificações calculadas a partir das datas

**Estado:** aceite, 19 de dezembro de 2026

## Contexto

As notificações têm de disparar com a app fechada, por isso são entregues ao sistema com antecedência. Sempre que algo muda, ou o telemóvel reinicia, o plano é refeito.

## Decisão

`NotificationPlanner` é uma função pura: recebe o tratamento e a hora atual e devolve a lista. Os dias de repetição contam-se a partir de uma data fixa do alerta, e não do que já foi enviado.

## Consequências

- Refazer o plano nunca repete um aviso, e não é preciso guardar um histórico de envios.
- Uma troca em atraso avisa todos os dias. Os outros avisos repetem-se uma vez por semana.
- O plano cobre 30 dias por omissão. Se a app não for aberta nesse período, é preciso um mecanismo que o renove (fase 2).

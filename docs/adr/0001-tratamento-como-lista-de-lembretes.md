# 0001: Tratamento como lista de lembretes

**Estado:** aceite, 19 de dezembro de 2026

## Contexto

A app serve para alinhadores e para aparelho fixo. Nos alinhadores, a troca é feita em casa. No aparelho, o ajuste é feito pelo dentista, por isso o ciclo é a consulta. Há ainda quem use os dois ao mesmo tempo.

## Decisão

Um `Treatment` guarda uma lista de `IReminderPlan`. O tipo de tratamento só decide com que lembretes começa. Cada lembrete sabe a sua próxima data, os seus alertas e como avançar.

## Consequências

- Um lembrete novo (elásticos, contenção) é uma classe nova. As existentes não mudam.
- Um tratamento misto não precisa de código especial.
- Para ações próprias, como anular uma troca, é preciso conhecer o tipo concreto do lembrete.

## Alternativa rejeitada

Uma classe base com subclasses `AlignerTreatment` e `BracesTreatment`. Um tratamento misto obrigaria a uma terceira, e as consultas ficariam repetidas.

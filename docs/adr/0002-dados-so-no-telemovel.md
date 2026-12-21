# 0002: Dados só no telemóvel

**Estado:** aceite, 19 de dezembro de 2026

## Contexto

A app guarda contactos, fotos dos dentes e dados de um tratamento. Uma conta com sincronização exigiria servidor, autenticação e mais obrigações de proteção de dados.

## Decisão

A versão 1 não tem conta. Os dados ficam no telemóvel, cifrados, e passam para outro equipamento por uma cópia de segurança protegida por palavra-passe.

## Consequências

- Funciona sem internet e sem custos de alojamento. A única exceção é a pesquisa de clínica (ADR 0008), que envia só o texto pesquisado.
- Dois equipamentos não ficam sincronizados.
- Sem cópia de segurança, perder o telemóvel é perder os dados. A app tem de o dizer.

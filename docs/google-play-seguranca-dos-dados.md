# Google Play: segurança dos dados e outras declarações

Respostas propostas para a Play Console, a partir do que a app faz (ver `privacidade.md`). Confirmar na consola antes de submeter: as definições da Google mudam.

## Política de privacidade

URL público obrigatório. Opção simples: o ficheiro `docs/privacidade.md` no GitHub, ou uma página do GitHub Pages com o mesmo texto.

## Segurança dos dados

**A app recolhe ou partilha algum dos tipos de dados exigidos?**

Para a Google, "recolher" é enviar dados para fora do telemóvel. Os dados do tratamento, contactos e documentos nunca saem, por isso não contam. A única exceção é a pesquisa de clínica:

| Pergunta | Resposta proposta | Porquê |
| --- | --- | --- |
| Dados recolhidos | Atividade da app: "Histórico de pesquisas na app" | O texto da pesquisa vai para o OpenStreetMap ou o Google Places |
| Processamento | Efémero (não guardado) | A app não guarda nem regista o pedido; só usa a resposta |
| Obrigatório ou opcional | Opcional | A pesquisa é facultativa; os campos podem ser escritos à mão |
| Finalidade | Funcionalidade da app | Preencher os contactos da clínica |
| Partilhados | Não | A Google considera "transferência iniciada pelo utilizador" como não partilha; confirmar na consola |
| Dados cifrados em trânsito | Sim | HTTPS |
| O utilizador pode pedir para apagar | Sim | Desinstalar apaga tudo; nada fica em servidores nossos |

Se a Google entender que uma pesquisa iniciada pelo utilizador, e não guardada, dispensa declaração, responder "Não recolhe dados". Na dúvida, declarar.

## Outras declarações

- **Anúncios**: não contém anúncios.
- **Acesso à app**: todas as funções sem início de sessão.
- **Público-alvo**: 18 anos ou mais (ou 13+). Não escolher faixas de crianças: obrigaria a cumprir a política "Famílias".
- **Apps de saúde**: a Play Console pede uma declaração de funcionalidades de saúde. Escolher algo como "gestão de medicação e tratamento" ou "lembretes de cuidados de saúde", e indicar que a app não é um dispositivo médico e não faz diagnóstico.
- **Permissões especiais**: nenhuma (não pede SMS, localização, contactos nem alarmes exatos).
- **Classificação de conteúdo**: questionário IARC, sem conteúdo sensível.

## Teste fechado

Contas pessoais novas precisam de 12 testadores durante 14 dias seguidos antes de publicar.

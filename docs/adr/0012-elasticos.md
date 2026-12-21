# 0012. Stock de elásticos, descontado pelo plano do ortodontista

Estado: aceite

## Contexto

Com aparelho fixo, e também com alinhadores, o ortodontista pede muitas vezes elásticos intermaxilares. O paciente recebe saquetas (cada saqueta traz elásticos todos iguais, do mesmo tamanho e força) e troca-os várias vezes por dia, porque perdem a força em poucas horas. Gasta muitos, e o stock acaba sem se dar por isso.

Os elásticos estavam fora da versão 1. Entram agora, só com stock, aviso e pedido. Lembrar cada troca ao longo do dia continua de fora, tal como as horas de uso.

Um botão "Troquei elásticos" para dar baixa foi posto de lado: seriam 3 ou 4 toques por dia, mais de mil num tratamento. Bastam alguns esquecimentos para o stock da app deixar de bater com o da gaveta.

## Decisão

1. **Um plano próprio, `ElasticsPlan`**, que se junta a qualquer tratamento (alinhadores ou aparelho fixo). Liga-se e desliga-se em Definições, Tratamento. Segue o `IReminderPlan`, como os outros lembretes (ADR 0001).
2. **O stock desce sozinho, pelo plano.** O utilizador indica as trocas por dia (1 a 12) e os elásticos por troca (1 a 6, normalmente 2: um de cada lado). A app guarda o stock contado num dia e calcula o de hoje: o contado menos (trocas × elásticos) por cada dia passado. Não há estado que dependa de a app ser aberta.
3. **Correções.** "Acertar stock" põe o número que está na gaveta, porque os elásticos partem e perdem-se. Cada alteração (receber, acertar, mudar o plano, pausar, retomar) fecha a conta do dia e recomeça a partir daí.
4. **Receber elásticos**: uma folha com duas rodas, saquetas (1 a 9) e elásticos por saqueta (1 a 200). A app lembra a última quantidade por saqueta. O 0 não é aceite.
5. **Níveis.** O tratamento começa no Nível 1. Quando o ortodontista muda a força, "Passar ao nível 2" (e seguintes) pergunta as saquetas recebidas e o stock recomeça com elas, porque os elásticos do nível anterior deixam de servir.
6. **Pausar.** Até retomar, durante 1 a 30 dias, ou até à próxima consulta, quando há uma marcada. Em pausa, o stock não desce e não há aviso de stock baixo. Uma pausa com data acaba sozinha nesse dia, com um aviso "Hoje volta aos elásticos".
7. **Aviso de stock**, quando os elásticos chegam para 7 dias ou menos, repetido uma vez por semana como o dos alinhadores. Segue o interruptor "Stock" das Opções.
8. **Pedir elásticos** por SMS ou email à clínica, "iguais aos que estou a usar agora". O nível é só da app: a clínica não o conhece, por isso a mensagem não o refere. Não é preciso consulta própria: as consultas continuam como estão.
9. **Guardado no mesmo JSON do tratamento** (ADR 0004), com um campo novo e opcional. Um tratamento sem elásticos continua a ser escrito na versão 1 do formato; com elásticos, na versão 2, que uma app antiga recusa em vez de perder os elásticos sem aviso.

O ecrã principal ganha um quadro "Elásticos" com o stock, o nível e até quando chegam. Tocar nele abre um menu: recebi, pedir, acertar, pausar ou retomar, passar ao nível seguinte. O widget não muda: mostra só os dias da troca de alinhador, por isso deixa de ser proposto no aparelho fixo.

A app não recomenda trocas nem elásticos: guarda o que o ortodontista disse.

## Consequências

- O stock na app é uma estimativa. Fica certo enquanto o plano estiver certo e o utilizador acertar de vez em quando.
- Só há um tipo de elástico ativo de cada vez. Dois tipos em simultâneo (por exemplo, um de cada lado) ficam para depois.
- A configuração inicial não pergunta pelos elásticos: ligam-se nas definições quando o ortodontista os pedir.

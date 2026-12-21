# Política de privacidade do Sorriso em Dia

Última atualização: 21 de dezembro de 2026

O Sorriso em Dia é uma app gratuita e de código aberto para acompanhar um tratamento com alinhadores dentários ou aparelho fixo. Esta política explica que dados a app usa e para onde vão. Em resumo: **ficam no seu telemóvel**.

## Que dados a app guarda

- O tratamento: tipo, datas das trocas, alinhadores em stock, consultas.
- Os seus contactos, se os escrever: nome, morada, telefone e email.
- Os contactos da clínica e do dentista, se os escrever.
- Os documentos que anexar (por exemplo, o plano de tratamento ou faturas).
- As preferências dos avisos.

Tudo isto fica numa base de dados **cifrada**, na área privada da app. A chave que a abre é guardada pelo Android Keystore do telemóvel e não sai dele.

## O que sai do telemóvel

- **Nada é enviado para servidores do Sorriso em Dia.** A app não tem conta, servidor nem sincronização.
- **Pesquisa de clínica.** Só quando escreve uma pesquisa no separador Dentista, o texto que escreveu é enviado ao serviço de pesquisa: o Nominatim do OpenStreetMap ([política de privacidade](https://osmfoundation.org/wiki/Privacy_Policy)) ou, em versões compiladas com essa chave, o Google Places ([política de privacidade](https://policies.google.com/privacy)). Esse serviço recebe também, como em qualquer pedido na internet, o endereço IP do telemóvel. A app não envia mais nada: nem o seu nome, nem a localização.
- **Ações que o utilizador inicia.** Enviar SMS, WhatsApp ou email à clínica, ligar, abrir o mapa ou pôr uma consulta no calendário abrem outra app já preenchida. É o utilizador que envia ou guarda, nessa app.
- **Cópia de segurança.** Só quando a cria, num ficheiro cifrado com uma palavra-passe que só o utilizador conhece, no sítio que escolher (pasta do telemóvel, Google Drive, outro). Sem a palavra-passe, ninguém a abre.

A cópia automática do Android e a transferência de dados entre telemóveis estão desligadas para esta app.

## O que a app não faz

- Não tem publicidade.
- Não tem estatísticas de utilização nem registo de erros enviado para fora.
- Não usa serviços Google como o Firebase.
- Não pede acesso à localização, aos contactos, às fotos, aos SMS nem ao calendário.
- Não vende nem partilha dados.

## Permissões

- **Internet**: só para a pesquisa de clínica.
- **Notificações**: para os avisos de troca, stock e consultas. São calculados e mostrados no próprio telemóvel.
- **Arranque do telemóvel**: para voltar a agendar os avisos depois de o telemóvel reiniciar.

## Widget

O widget do ecrã principal mostra só os dias que faltam para a troca e o stock. Nunca mostra dados pessoais.

## Apagar os dados

Desinstalar a app apaga todos os dados do telemóvel. As cópias de segurança que criou ficam onde as guardou, até as apagar.

## Saúde

A app lembra o plano que o seu dentista definiu. Não dá conselhos médicos nem avalia o tratamento.

## Crianças

A app não se dirige especialmente a crianças e não recolhe dados de ninguém.

## Contacto

Dúvidas ou pedidos: abra uma *issue* em https://github.com/m00s77/SorrisoEmDia/issues.

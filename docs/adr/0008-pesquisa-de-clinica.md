# 0008: Pesquisa de clínica com OpenStreetMap e Google Places opcional

**Estado:** aceite, 21 de dezembro de 2026

## Contexto

Preencher à mão o nome, a morada e o telefone da clínica é trabalhoso. Uma pesquisa pelo nome pode sugerir estes dados, que o utilizador confirma ou corrige antes de guardar.

Há duas fontes possíveis:

- **OpenStreetMap (Nominatim):** gratuito, sem chave e sem serviços Google. Em dezembro de 2026, dos 962 dentistas portugueses no OpenStreetMap, 44% tinham rua, 23% telefone e 7% email. Muitas clínicas pequenas não estão lá.
- **Google Places (Text Search, New):** encontra quase sempre a clínica, com telefone, mas não tem email. Precisa de uma chave com faturação ativa. Pedir o telefone põe cada pesquisa no escalão Enterprise, com 1 000 pesquisas grátis por mês. Os termos limitam guardar os resultados.

As duas funcionam por HTTPS, por isso funcionam em Android sem serviços Google, na Huawei e num futuro iOS.

## Decisão

- `IClinicSearch` na Application, com uma implementação para cada fonte na Infrastructure.
- Sem chave, a app usa só o OpenStreetMap. Com chave, usa o Google e recorre ao OpenStreetMap quando o Google falha (sem rede, quota esgotada, chave recusada).
- A chave nunca entra no repositório. Vem de `src/SorrisoEmDia.Mobile/secrets.local.props`, ignorado pelo git (modelo em `secrets.local.props.example`), ou de `-p:GooglePlacesApiKey=...` no CI. A compilação grava-a como metadado do assembly.
- A chave deve ficar restrita à Places API (New) e à app Android (pacote e SHA-1 do certificado, que a app envia nos cabeçalhos `X-Android-Package` e `X-Android-Cert`), com uma quota diária de 32 pesquisas. Assim nunca passa da quota grátis: quem extrair a chave do APK gasta no máximo as pesquisas desse dia.
- A pesquisa só sugere. Os campos ficam editáveis e nada é guardado sem carregar em Guardar. A posição encontrada guarda-se com o contacto para o mapa abrir no sítio exato; se o utilizador mudar a morada à mão, a posição é esquecida.
- Só sai do telemóvel o texto escrito na pesquisa, nunca os dados do utilizador. O Nominatim recebe um User-Agent com o nome da app e o link do repositório, um pedido por segundo no máximo, e só quando se carrega em Procurar, como pede a sua política de uso.
- O ecrã mostra o crédito da fonte: "Dados © contribuidores do OpenStreetMap" ou "Resultados do Google".

## Consequências

- A app passa a pedir a permissão INTERNET. Os dados continuam só no telemóvel (ADR 0002); a internet serve apenas para esta pesquisa.
- Com o OpenStreetMap, o telefone falta muitas vezes e o email quase sempre. O ecrã diz o que falta preencher.
- Com o Google, guardar para sempre a morada e o telefone pode ir contra os termos. Antes de publicar com chave, rever os termos ou guardar só o que o utilizador confirmou.
- A quota diária e a restrição da chave são configuradas à mão na Google Cloud, fora do repositório.

# Publicar na Google Play

Passos para gerar o pacote assinado. Nada daqui vai para o repositório: nem a keystore, nem a palavra-passe.

## 1. Criar a chave de envio (uma vez)

A Google Play usa a **assinatura de apps da Play**: a Google guarda a chave final da app, e nós assinamos cada envio com uma **chave de envio** (*upload key*). Se a chave de envio se perder, a Google pode substituí-la. A chave final nunca sai da Google.

Num terminal, numa pasta **fora do repositório** (por exemplo `C:\Users\<nome>\keys`):

```powershell
keytool -genkeypair -v -keystore sorriso-em-dia-upload.jks -alias upload -keyalg RSA -keysize 4096 -validity 10000
```

O `keytool` vem com o JDK que o Visual Studio instala. Pede uma palavra-passe e alguns dados para o certificado. Guarde a keystore e a palavra-passe num gestor de palavras-passe e numa cópia fora do computador.

## 2. Dizer ao projeto onde está a chave

Copie `src/SorrisoEmDia.Mobile/signing.local.props.example` para `signing.local.props`, na mesma pasta, e ponha o caminho da keystore. O git ignora este ficheiro.

A palavra-passe nunca fica escrita num ficheiro. Lê-se da variável de ambiente `SORRISO_SIGNING_PASSWORD`, na sessão do terminal onde compila:

```powershell
$env:SORRISO_SIGNING_PASSWORD = Read-Host -AsSecureString "Palavra-passe da keystore" | ConvertFrom-SecureString -AsPlainText
```

## 3. Gerar o pacote

1. Subir `ApplicationVersion` (inteiro) e, se for o caso, `ApplicationDisplayVersion` no `SorrisoEmDia.Mobile.csproj`. Atualizar o `CHANGELOG.md`.
2. Compilar:

```powershell
dotnet publish src/SorrisoEmDia.Mobile -f net11.0-android -c Release -o publish
```

3. Enviar `publish/pt.sorrisoemdia.app-Signed.aab` na Play Console.

A compilação para com um erro se a keystore não existir ou se faltar a variável de ambiente. Sem `signing.local.props`, avisa que o pacote vai assinado com a chave de depuração, que a Google Play recusa (serve para testar no telemóvel).

## 4. Depois do primeiro envio

- Na Play Console, em *Integridade da app*, copie a impressão digital SHA-1 da **chave de assinatura da app** (não a de envio). É essa que conta para restringir a chave do Google Places (ADR 0008).
- O identificador da app, `pt.sorrisoemdia.app`, fica fixo a partir do primeiro envio.

## Integração contínua

No GitHub Actions, a keystore entra como segredo em base64 e é escrita num ficheiro temporário. O caminho passa por `-p:AndroidSigningKeyStore=...` e a palavra-passe pela variável `SORRISO_SIGNING_PASSWORD`, também um segredo. Fica para o passo 6 da fase 2.

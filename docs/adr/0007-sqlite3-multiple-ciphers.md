# 0007: SQLite3 Multiple Ciphers em vez de bundle_e_sqlcipher

**Estado:** aceite, 21 de dezembro de 2026. Altera a biblioteca do ADR 0004; o formato do ficheiro fica igual.

## Contexto

No Pixel 9, o Android avisava que a `libe_sqlcipher.so` (arm64) não é compatível com páginas de 16 KB: o segmento RELRO não está alinhado. Os segmentos LOAD estão alinhados a 16 KB, mas o fim do RELRO só a 4 KB. A Google Play exige compatibilidade com 16 KB, e telemóveis novos já arrancam com páginas de 16 KB. `SQLitePCLRaw.bundle_e_sqlcipher` 2.1.11 é a última versão, e a linha 3 do SQLitePCLRaw deixou de ter SQLCipher.

## Decisão

- Trocar `sqlite-net-sqlcipher` por `sqlite-net-base` com `SQLite3MC.PCLRaw.bundle` (SQLite3 Multiple Ciphers), mantido e com bibliotecas Android ligadas com o RELRO num segmento à parte.
- Abrir cada ligação no esquema SQLCipher 4 (`PRAGMA cipher = 'sqlcipher'`, `PRAGMA legacy = 4`) antes da chave. Os ficheiros já escritos continuam a abrir com a mesma chave do Keystore.
- Um teste abre um ficheiro escrito pela biblioteca antiga (`Fixtures/sqlcipher4-written-by-e_sqlcipher.db3`, sem dados pessoais).

## Consequências

- O aviso deixou de aparecer no Pixel 9, e os dados que lá estavam abriram.
- A compatibilidade com o SQLCipher fica nas mãos de outro projeto. O teste com o ficheiro antigo protege-a.
- Antes de publicar, confirmar com `llvm-readelf -l` ou com o Android Studio que todas as bibliotecas `.so` do APK estão alinhadas.

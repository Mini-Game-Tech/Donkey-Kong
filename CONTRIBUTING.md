# Contributing

Grazie per l'interesse nel contribuire a questo progetto!

## Come contribuire

1. **Apri una issue** per bug, proposte o domande (così possiamo allinearci prima del lavoro).
2. **Crea un branch** descrittivo dal branch principale.
3. **Fai modifiche piccole e mirate**, mantenendo lo stile del codice esistente.
4. **Verifica** che il progetto compili ed esegua correttamente.
5. **Apri una Pull Request** descrivendo chiaramente cosa cambia e perché.

## Setup di sviluppo

Requisiti: .NET SDK 8.0.

```bash
dotnet restore
dotnet build
dotnet run
```

Smoke test rapido (non interattivo):

```bash
dotnet run -- --smoke-test
```

## Linee guida

- Mantieni la struttura del progetto esistente (`Core/`, `Entities/`, `Graphics/`, `Utils/`, `World/`).
- Il gioco deve restare **autocontenuto**: niente dipendenze da asset esterni.
- Evita modifiche non correlate nello stesso PR.
- Per bugfix, includi (quando possibile) i passi per riprodurre il problema.
- Non includere file generati (`bin/`, `obj/`) nei commit.

## Stile codice

- C# moderno, nullable abilitato, nomi chiari.
- Mantieni le classi piccole e con responsabilità ben definite.
- Preferisci soluzioni semplici e leggibili.

## Segnalazione bug

Quando apri una issue per un bug, includi se possibile:

- sistema operativo e versione
- versione .NET (`dotnet --version`)
- passi per riprodurre
- comportamento atteso vs comportamento osservato
- log/stack trace

## Licenza

Contribuendo, accetti che i tuoi contributi siano rilasciati sotto licenza [MIT](LICENSE).

# Donkey Kong (Raylib-cs)

Remake in C# di **Donkey Kong** realizzato con [Raylib-cs](https://github.com/ChrisDill/Raylib-cs).  
Il progetto è completamente autocontenuto: **nessun asset esterno** (sprite e suoni sono generati proceduralmente a runtime) e nessuna cartella `assets` necessaria.

## Caratteristiche

- Menu principale con: **Gioca**, **Come giocare**, **Impostazioni**, **Esci**
- Impostazioni in-game: audio on/off, difficoltà (Normale/Difficile), mostra FPS
- Gameplay classico a schermata singola:
  - piattaforme inclinate e scale
  - barili lanciati da Donkey Kong che rotolano e (a volte) scendono dalle scale
  - salto dei barili per ottenere punti
  - bonus tempo che diminuisce
  - vite, punteggio e high score
- Stati di gioco: menu, how-to-play, impostazioni, gioco, pausa, livello completato, game over
- Effetti sonori procedurali (con possibilità di disattivarli)
- Controlli da tastiera e supporto mouse nel menu

## Requisiti

- [.NET SDK 8.0](https://dotnet.microsoft.com/download) (il progetto targetta `net8.0`)
- Una piattaforma supportata da Raylib (Windows, Linux, macOS)

> Nota: al primo avvio `dotnet` scaricherà automaticamente il pacchetto NuGet `Raylib-cs`.

## Esecuzione

Dalla cartella del progetto:

```bash
dotnet run
```

Build release:

```bash
dotnet build -c Release
```

### Smoke test (avvio rapido non interattivo)

Per verificare che il gioco si avvii e renderizzi correttamente alcuni stati:

```bash
dotnet run -- --smoke-test
```

## Controlli

| Azione | Tasti |
|---|---|
| Muovi | Frecce sinistra/destra oppure `A` / `D` |
| Sali / Scendi scala | Frecce su/giù oppure `W` / `S` |
| Salta | `Spazio` |
| Pausa | `P` oppure `Esc` (durante la partita) |
| Ricomincia round | `R` |
| Conferma menu | `Invio` / `Spazio` / Click mouse |
| Mostra FPS | `F3` |

## Struttura del progetto

```text
.
├── Core/        # Config, stato gioco, controller, menu, impostazioni
├── Entities/    # Player, DonkeyKong, Barrel
├── Graphics/    # AssetManager (generazione procedural), Renderer
├── Utils/       # Collisioni
├── World/       # Dati livello (travi/scale)
├── Program.cs   # Entry point
└── Donkey_Kong.csproj
```

## Note tecniche

- Il rendering usa coordinate logiche (256x256) scalate alla finestra.
- Le texture (Mario, Donkey Kong, Pauline, barile, cuore) e i suoni (jump, score, hit, menu, start, win) vengono creati a runtime da `Graphics/AssetManager.cs`.
- Non sono richiesti file di risorse esterni.

## Licenza

Distribuito sotto licenza MIT. Vedi [LICENSE](LICENSE).

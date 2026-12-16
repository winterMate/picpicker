# PicPicker

[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · **Italiano** · [Svenska](README.sv.md)

[![CI](https://github.com/winterMate/picpicker/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/winterMate/picpicker/actions/workflows/ci.yml?query=branch%3Amain)
[![Ultima versione](https://img.shields.io/github/v/release/winterMate/picpicker?label=release)](https://github.com/winterMate/picpicker/releases/latest)
[![Licenza: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

PicPicker è un’applicazione desktop per fare in fretta una cernita delle immagini. Mostra le
immagini delle tue cartelle una alla volta: il pollice in su tiene un’immagine, il pollice in giù
la scarta. Le immagini tenute vengono copiate in una cartella a tua scelta e si possono poi
distribuire in album, ognuno dei quali diventa una sottocartella.

![Un’immagine tenuta, con i passi sopra e sotto il pollice in giù e il pollice in su](docs/screenshots/select.jpg)

- **Gli originali non vengono mai modificati.** PicPicker si limita a leggerli e a farne delle
  copie.
- **Tutto resta sul tuo computer.** Niente account, niente cloud, niente caricamenti.
- **Un tasto per immagine.** I tasti freccia bastano per scorrere centinaia di immagini.
- **Fermati quando vuoi.** Ogni decisione viene salvata subito; riprendi più tardi da dove eri
  rimasto.

Funziona su Windows, macOS e Linux e parla inglese, tedesco, spagnolo, francese, italiano e
svedese.

## Installazione

Scarica il file adatto al tuo computer
dall’[ultima versione](https://github.com/winterMate/picpicker/releases/latest). Non serve
installare nient’altro.

| Sistema | File | Che cosa fare |
|---|---|---|
| Windows | `PicPicker-…-win-x64-setup.exe` | Esegui il programma di installazione. Non richiede diritti di amministratore e, se lasci attiva l’opzione, aggiunge «Apri in PicPicker» al menu contestuale delle cartelle. |
| Windows, senza installazione | `PicPicker-…-win-x64.zip` | Decomprimilo dove vuoi e avvia `PicPicker.exe`. |
| macOS, Apple Silicon (M1 e successivi) | `PicPicker-…-osx-arm64.zip` | Decomprimilo e sposta `PicPicker.app` in «Applicazioni». |
| macOS, Intel | `PicPicker-…-osx-x64.zip` | Lo stesso. |
| Linux | `PicPicker-…-linux-x64.tar.gz` | Decomprimilo e avvia `PicPicker` nella cartella `PicPicker`. |

Per Windows e Linux su processori ARM, prendi i file con `arm64` nel nome.

PicPicker non è firmato con un certificato di Microsoft o di Apple, perciò entrambi i sistemi
chiedono conferma prima del primo avvio:

- **Windows** mostra «PC protetto da Windows». Scegli «Ulteriori informazioni» e poi «Esegui
  comunque».
- **macOS** avvisa che non è stato possibile verificare l’applicazione. Apri Impostazioni di
  Sistema, vai su «Privacy e sicurezza», scorri verso il basso e scegli «Apri comunque» accanto
  a PicPicker. Serve una volta sola.
- **Linux** richiede la libreria `libfontconfig1`, già presente sulla maggior parte dei sistemi
  desktop.

## Come funziona

Il lavoro è organizzato in **progetti**. Un progetto è un elenco di cartelle di origine, dove si
trovano le tue immagini, e una cartella di destinazione, dove finiscono le immagini che tieni.
Scegli «Nuovo progetto», aggiungi le cartelle, e PicPicker mostra la prima immagine. Puoi anche
avviare PicPicker con una cartella solo per darle un’occhiata; chiede un progetto non appena
tieni o scarti qualcosa.

Sopra l’immagine ci sono i tre passi. Puoi passare dall’uno all’altro in qualsiasi momento.

La prima volta che avvii PicPicker, una breve introduzione presenta questi passi, e alcuni
suggerimenti sotto l’immagine accompagnano le tue prime decisioni. Un suggerimento scompare
quando hai fatto ciò che descrive o hai scelto «Ho capito»; «Non mostrare più suggerimenti» li
disattiva tutti. «Aiuto» → «Introduzione» mostra di nuovo l’introduzione e fa tornare i
suggerimenti.

### 1 · Seleziona

Scorri tutte le immagini e decidi: il pollice in su tiene un’immagine, il pollice in giù la
scarta. Usa i pulsanti, oppure `↑` e `↓` sulla tastiera. `→` salta un’immagine senza decidere,
`←` torna indietro, e ogni decisione si può cambiare in seguito.

### 2 · Affina

Hai tenuto troppe immagini? L’affinamento mostra di nuovo solo quelle tenute, così puoi togliere
le più deboli. Ripetilo tutte le volte che vuoi.

**Salva selezione** copia poi le immagini tenute nella cartella di destinazione. Se più tardi
cambi idea e salvi di nuovo, PicPicker aggiunge e rimuove copie di conseguenza. Rimuove soltanto
copie che ha creato lui stesso.

### 3 · Assegna agli album

Crea degli album, ognuno con un nome e un’icona: uno per ogni persona che deve ricevere delle
immagini, oppure «Fotolibro», «Stampe», «Calendario». Poi scorri le immagini tenute e metti
ciascuna in uno o più album con un clic o con i tasti numerici. «Tutti» contrassegna un’immagine
che va in ogni album.

![Un’immagine tenuta con gli album Nora, Ben e Tutti tra cui scegliere](docs/screenshots/assign.jpg)

**Finalizza** crea nella cartella di destinazione una sottocartella per ogni album e vi copia le
immagini. Come il salvataggio, si può ripetere dopo aver fatto modifiche.

### Panoramica

La panoramica mostra a che punto sei in ogni passo, qual è il passo successivo e quante immagini
ha ciascun album. Un clic su un album mostra solo le sue immagini.

![La panoramica con i tre passi, gli album e la cartella di destinazione](docs/screenshots/overview.png)

## Scorciatoie da tastiera

Si può fare tutto con il mouse, ma con la tastiera si fa prima. Premi `?` nell’applicazione per
l’elenco completo.

| Azione | Tasto |
|---|---|
| Tieni (pollice in su) | `↑`, `J` o `Y` |
| Scarta (pollice in giù) | `↓` o `N` |
| Immagine successiva, senza decidere | `→` o Spazio |
| Immagine precedente | `←` |
| Affina la selezione, attiva/disattiva | `V` |
| Salva selezione | `S` |
| Metti in un album, o togli di nuovo | `1` … `9` |
| Contrassegna per «Tutti» | `0` o `A` |
| Togli da tutti gli album | Backspace |
| Annulla l’ultima decisione o assegnazione | `Ctrl + Z` (macOS: `Cmd + Z`) |
| Schermo intero, attiva/disattiva | `F` |
| Mostra le scorciatoie | `?` |
| Esci | `Esc` o `Q` |

## Buono a sapersi

- **Formati immagine:** JPEG, PNG, GIF, WebP, BMP, TIFF e HEIC/HEIF. I video e i file RAW non
  vengono mostrati.
- **Le sottocartelle** delle cartelle di origine sono incluse.
- **I nomi dei file** restano come sono. Se due immagini tenute hanno lo stesso nome, la seconda
  copia riceve un suffisso, per esempio `holiday_2.jpg`; non viene mai sovrascritto nulla.
- **Il progetto** è il file `picpicker-project.json` nella cartella di destinazione. Contiene
  tutte le decisioni e gli album, quindi una cartella di destinazione si può spostare o salvare
  in una copia di sicurezza insieme al suo progetto.
- **La lingua** segue quella del sistema al primo avvio e si può cambiare in qualsiasi momento
  nel menu «Lingua».
- **Se qualcosa va storto** e PicPicker non se lo aspettava, lo segnala e annota i dettagli nel
  file `picpicker.log`: in `%AppData%\PicPicker` su Windows, in `~/Library/Application
  Support/PicPicker` su macOS e in `~/.config/PicPicker` su Linux. Le tue decisioni vengono
  salvate nel momento in cui le prendi, quindi non va perso nulla. Conviene allegare il file
  quando segnali un problema.

## Licenza

PicPicker è libero e open source, pubblicato con la [licenza MIT](LICENSE). Contiene software di
terzi, elencato con le relative licenze in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) (in
inglese).

## Sviluppo

Come compilare, testare e impacchettare PicPicker, e com’è organizzato il repository, è descritto
in [DEVELOPMENT.md](DEVELOPMENT.md) (in inglese). La specifica completa (in tedesco) si trova in
[SPEC.md](SPEC.md).

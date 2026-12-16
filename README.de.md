# PicPicker

[English](README.md) · **Deutsch** · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Svenska](README.sv.md)

[![CI](https://github.com/winterMate/picpicker/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/winterMate/picpicker/actions/workflows/ci.yml?query=branch%3Amain)
[![Neueste Version](https://img.shields.io/github/v/release/winterMate/picpicker?label=release)](https://github.com/winterMate/picpicker/releases/latest)
[![Lizenz: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

PicPicker ist eine Desktop-Anwendung, mit der sich Bilder schnell aussortieren lassen. Sie zeigt
die Bilder aus deinen Ordnern nacheinander an: Daumen hoch behält ein Bild, Daumen runter
verwirft es. Die behaltenen Bilder werden in einen Ordner deiner Wahl kopiert und lassen sich
anschließend auf Alben verteilen, von denen jedes ein Unterordner wird.

![Ein behaltenes Bild, darüber die Schritte, darunter Daumen runter und Daumen hoch](docs/screenshots/select.jpg)

- **Deine Originale werden nie verändert.** PicPicker liest sie nur und legt Kopien an.
- **Alles bleibt auf deinem Computer.** Es gibt kein Konto, keine Cloud und keinen Upload.
- **Eine Taste pro Bild.** Die Pfeiltasten genügen, um Hunderte von Bildern durchzugehen.
- **Hör auf, wann du möchtest.** Jede Entscheidung wird sofort gespeichert; später geht es
  dort weiter, wo du aufgehört hast.

PicPicker läuft unter Windows, macOS und Linux und spricht Englisch, Deutsch, Spanisch,
Französisch, Italienisch und Schwedisch.

## Installieren

Lade die Datei für deinen Computer von der
[neuesten Version](https://github.com/winterMate/picpicker/releases/latest) herunter. Sonst muss
nichts installiert werden.

| System | Datei | Was zu tun ist |
|---|---|---|
| Windows | `PicPicker-…-win-x64-setup.exe` | Führe das Installationsprogramm aus. Es braucht keine Administratorrechte und fügt, wenn du die Option eingeschaltet lässt, „In PicPicker öffnen“ zum Rechtsklick-Menü von Ordnern hinzu. |
| Windows, ohne Installation | `PicPicker-…-win-x64.zip` | Entpacke sie an beliebiger Stelle und starte `PicPicker.exe`. |
| macOS, Apple Silicon (M1 und neuer) | `PicPicker-…-osx-arm64.zip` | Entpacke sie und verschiebe `PicPicker.app` in „Programme“. |
| macOS, Intel | `PicPicker-…-osx-x64.zip` | Genauso. |
| Linux | `PicPicker-…-linux-x64.tar.gz` | Entpacke sie und starte `PicPicker` im Ordner `PicPicker`. |

Für Windows und Linux auf ARM-Prozessoren nimmst du die Dateien mit `arm64` im Namen.

PicPicker ist nicht mit einem Zertifikat von Microsoft oder Apple signiert, deshalb fragen beide
Systeme vor dem ersten Start nach:

- **Windows** zeigt „Der Computer wurde durch Windows geschützt“. Wähle „Weitere
  Informationen“ und dann „Trotzdem ausführen“.
- **macOS** meldet, dass die Anwendung nicht überprüft werden konnte. Öffne die
  Systemeinstellungen, geh zu „Datenschutz & Sicherheit“, scrolle nach unten und wähle neben
  PicPicker „Dennoch öffnen“. Das ist nur einmal nötig.
- **Linux** braucht die Bibliothek `libfontconfig1`, die auf den meisten Desktop-Systemen
  bereits vorhanden ist.

## So funktioniert es

Gearbeitet wird in **Projekten**. Ein Projekt ist eine Liste von Quellordnern, in denen deine
Bilder liegen, und ein Zielordner, in den die behaltenen Bilder kommen. Wähle „Neues
Projekt“, füge die Ordner hinzu, und PicPicker zeigt das erste Bild. Du kannst PicPicker auch
mit einem Ordner starten, um ihn nur durchzusehen; nach einem Projekt fragt es, sobald du etwas
behältst oder verwirfst.

Über dem Bild stehen die drei Schritte. Zwischen ihnen kannst du jederzeit wechseln.

Beim ersten Start zeigt PicPicker eine kurze Einführung in diese Schritte, und Hinweise unter
dem Bild begleiten deine ersten Entscheidungen. Ein Hinweis verschwindet, sobald du getan hast,
was er beschreibt, oder „Verstanden“ wählst; „Keine Hinweise mehr“ schaltet alle ab. „Hilfe“ →
„Einführung“ zeigt die Einführung erneut und bringt die Hinweise zurück.

### 1 · Auswählen

Geh alle Bilder durch und entscheide: Daumen hoch behält ein Bild, Daumen runter
verwirft es. Nimm dazu die Schaltflächen oder `↑` und `↓` auf der Tastatur. `→` überspringt
ein Bild ohne Entscheidung, `←` geht zurück, und jede Entscheidung lässt sich später ändern.

### 2 · Verfeinern

Zu viele Bilder behalten? Beim Verfeinern erscheinen nur die behaltenen Bilder noch einmal,
sodass du die schwächeren herausnehmen kannst. Wiederhole das, so oft du möchtest.

**Auswahl speichern** kopiert die behaltenen Bilder dann in den Zielordner. Wenn du es dir
später anders überlegst und erneut speicherst, ergänzt und entfernt PicPicker Kopien
entsprechend. Es entfernt immer nur Kopien, die es selbst angelegt hat.

### 3 · Alben zuordnen

Lege Alben an, jedes mit einem Namen und einem Icon: eines für jede Person, die Bilder
bekommen soll, oder „Fotobuch“, „Abzüge“, „Kalender“. Geh dann die behaltenen Bilder durch
und lege jedes mit einem Klick oder den Zifferntasten in ein oder mehrere Alben. „Alle“
kennzeichnet ein Bild, das in jedes Album gehört.

![Ein behaltenes Bild mit den Alben Nora, Ben und Alle zur Auswahl](docs/screenshots/assign.jpg)

**Finalisieren** legt im Zielordner für jedes Album einen Unterordner an und kopiert die Bilder
hinein. Wie das Speichern lässt es sich nach Änderungen wiederholen.

### Übersicht

Die Übersicht zeigt, wo du in jedem Schritt stehst, was der nächste Schritt ist und wie viele
Bilder jedes Album hat. Ein Klick auf ein Album zeigt nur dessen Bilder.

![Die Übersicht mit den drei Schritten, den Alben und dem Zielordner](docs/screenshots/overview.png)

## Tastenkürzel

Alles lässt sich mit der Maus erledigen, aber mit der Tastatur geht es schneller. Drücke
in der Anwendung `?` für die vollständige Liste.

| Aktion | Taste |
|---|---|
| Behalten (Daumen hoch) | `↑`, `J` oder `Y` |
| Verwerfen (Daumen runter) | `↓` oder `N` |
| Nächstes Bild, ohne Entscheidung | `→` oder Leertaste |
| Vorheriges Bild | `←` |
| Auswahl verfeinern ein/aus | `V` |
| Auswahl speichern | `S` |
| In ein Album legen oder wieder herausnehmen | `1` … `9` |
| Für „Alle“ kennzeichnen | `0` oder `A` |
| Aus allen Alben entfernen | Rücktaste |
| Letzte Entscheidung oder Zuordnung rückgängig | `Strg + Z` (macOS: `Cmd + Z`) |
| Vollbild ein/aus | `F` |
| Tastenkürzel anzeigen | `?` |
| Beenden | `Esc` oder `Q` |

## Gut zu wissen

- **Bildformate:** JPEG, PNG, GIF, WebP, BMP, TIFF und HEIC/HEIF. Videos und RAW-Dateien werden
  nicht angezeigt.
- **Unterordner** der Quellordner werden einbezogen.
- **Dateinamen** bleiben, wie sie sind. Haben zwei behaltene Bilder denselben Namen, bekommt die
  zweite Kopie einen Zusatz wie `holiday_2.jpg`; überschrieben wird nie etwas.
- **Das Projekt** ist die Datei `picpicker-project.json` im Zielordner. Sie enthält alle
  Entscheidungen und Alben, sodass sich ein Zielordner zusammen mit seinem Projekt verschieben
  oder sichern lässt.
- **Die Sprache** richtet sich beim ersten Start nach deinem System und lässt sich jederzeit im
  Menü „Sprache“ ändern.
- **Wenn etwas schiefgeht**, womit PicPicker nicht gerechnet hat, sagt es das und hält die
  Einzelheiten in der Datei `picpicker.log` fest: unter Windows in `%AppData%\PicPicker`, unter
  macOS in `~/Library/Application Support/PicPicker` und unter Linux in `~/.config/PicPicker`.
  Deine Entscheidungen werden in dem Moment gespeichert, in dem du sie triffst, es geht also
  nichts verloren. Es lohnt sich, die Datei anzuhängen, wenn du ein Problem meldest.

## Lizenz

PicPicker ist frei und quelloffen, veröffentlicht unter der [MIT-Lizenz](LICENSE). Es enthält
Software anderer, die mit ihren Lizenzen in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)
(auf Englisch) aufgeführt ist.

## Entwicklung

Wie PicPicker gebaut, getestet und paketiert wird und wie das Repository aufgebaut ist,
beschreibt [DEVELOPMENT.md](DEVELOPMENT.md) (auf Englisch). Die vollständige Spezifikation (auf
Deutsch) steht in [SPEC.md](SPEC.md).

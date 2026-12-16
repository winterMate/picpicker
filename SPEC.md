# PicPicker – Spezifikation

## 1. Zweck

PicPicker ist eine eigenständige Desktop-Anwendung zum schnellen Aussortieren von Bildern. Die Arbeit ist in **Projekten** organisiert: Ein Projekt besteht aus einer frei wählbaren Liste von Quellordnern und genau einem Zielordner. PicPicker zeigt alle Bilder aus den Quellordnern nacheinander an. Zu jedem Bild entscheidet man per Daumen hoch oder Daumen runter, ob man es behalten möchte. Die Auswahl lässt sich in weiteren Durchgängen verfeinern. Erst mit „Auswahl speichern“ werden die behaltenen Bilder in den Zielordner kopiert. Anschließend lassen sich die ausgewählten Bilder Alben zuordnen (z. B. „Nora“, „Fotobuch“ oder „Alle“); beim Finalisieren entsteht je Album ein Unterordner mit den zugeordneten Bildern.

Der gesamte Stand eines Projekts (Quellordner, Entscheidungen, Alben, Zuordnungen, angelegte Kopien) liegt in einer Projektdatei im JSON-Format im Zielordner.

## 2. Grundsätze

- **Eigenständige Desktop-Anwendung:** Ein einzelnes Programm mit eigenem Fenster. Kein Browser, kein Server, kein Container, keine separat zu installierende Laufzeitumgebung.
- **Rein lokal:** Keine Netzwerkzugriffe, keine Cloud, kein Konto.
- **Originale bleiben unangetastet:** Quelldateien werden nie verschoben, umbenannt, verändert oder gelöscht. Es wird ausschließlich kopiert.
- **Einfach, eindeutig, schnell:** Oberfläche und Steuerung sind darauf ausgerichtet, die Auswahl so schnell und mühelos wie möglich zu treffen. Jede Entscheidung ist mit einem einzigen Tastendruck möglich. Im Zweifel hat Einfachheit Vorrang vor zusätzlichen Funktionen (Einzelheiten in Abschnitt 5.1).
- **Projektdatei als einzige Wahrheit:** Alles, was zum Fortsetzen eines Projekts nötig ist, steht in der Projektdatei. Außerhalb davon merkt sich die Anwendung nur Komforteinstellungen (zuletzt geöffnete Projekte, Fenstergröße, ob Einführung und Hinweise schon gezeigt wurden).

## 3. Begriffe

| Begriff | Bedeutung |
|---|---|
| Projekt | Eine Bilderauswahl: eine Liste von Quellordnern, ein Zielordner und der gesamte Auswahlstand dazu. |
| Projektdatei | Die Datei `picpicker-project.json` im Zielordner. Sie enthält den vollständigen Stand des Projekts im JSON-Format (siehe Abschnitt 8). |
| Quellordner | Ein Ordner, aus dem Bilder gelesen werden. Ein Projekt kann beliebig viele haben. |
| Zielordner | Der Ordner, in den behaltene Bilder kopiert werden und in dem die Projektdatei liegt. Genau einer pro Projekt. |
| Entscheidung | Der Status eines Bildes: *offen*, *behalten* (Daumen hoch) oder *verworfen* (Daumen runter). |
| Verfeinern | Ein weiterer Durchgang, der nur die aktuell behaltenen Bilder zeigt. |
| Auswahl speichern | Der Schritt, der den Zielordner mit der Auswahl abgleicht. Nur hier wird kopiert. |
| Album | Eine vom Nutzer angelegte, benannte Sammlung behaltener Bilder mit Icon, z. B. „Nora“ oder „Fotobuch“. Wofür ein Album steht – eine Person, einen Anlass, einen Zweck –, legt der Nutzer fest. Zusätzlich gibt es immer die Auswahl „Alle“; sie ist kein eigenes Album, sondern kennzeichnet Bilder, die in alle Alben gehören. |
| Zuordnung | Die Angabe, zu welchen Alben ein behaltenes Bild gehört. Ein Bild kann beliebig vielen Alben zugeordnet sein oder stattdessen „Alle“. |
| Finalisieren | Der Schritt, der die Unterordner je Album anlegt und mit den Zuordnungen abgleicht. |

## 4. Funktionale Anforderungen

### 4.1 Projekte anlegen und öffnen

- **F1** Beim Start erscheint der Startbildschirm mit den Möglichkeiten **Neues Projekt**, **Projekt öffnen** und einer Liste der zuletzt geöffneten Projekte. Ist noch kein Projekt bekannt, wird direkt nach einem neuen Projekt gefragt.
- **F1a** **Neues Projekt:** Der Nutzer wählt über die Ordnerdialoge des Betriebssystems einen oder mehrere Quellordner (beliebig viele, Reihenfolge änderbar, einzelne wieder entfernbar) und genau einen Zielordner. Optional vergibt er einen Projektnamen; Vorgabe ist der Name des Zielordners.
- **F1b** **Projekt öffnen:** Der Nutzer wählt im Dateidialog eine Projektdatei. Alternativ kann der Pfad einer Projektdatei oder eines Zielordners, der eine enthält, beim Programmstart als Argument übergeben werden. Jeder andere Ordner und jede andere Datei als Argument öffnet die Schnellansicht (Abschnitt 4.10).
- **F2** Existiert der Zielordner nicht, wird er angelegt. Mit dem Anlegen des Projekts wird die Projektdatei sofort in den Zielordner geschrieben.
- **F2a** Pro Zielordner gibt es höchstens ein Projekt. Enthält der gewählte Zielordner bereits eine Projektdatei, wird angeboten, dieses Projekt zu öffnen; es wird nicht überschrieben.
- **F3** Der Zielordner darf nicht mit einem Quellordner identisch sein. Liegt er innerhalb eines Quellordners, wird er beim Einlesen übersprungen.
- **F4** Nicht vorhandene oder nicht lesbare Quellordner werden gemeldet; die übrigen werden trotzdem verarbeitet.
- **F4a** Die Quellordner eines bestehenden Projekts lassen sich nachträglich ergänzen oder entfernen. Bilder aus hinzugekommenen Ordnern werden als *offen* aufgenommen. Bilder aus entfernten Ordnern werden wie verschwundene Bilder behandelt (F25); der Ordner bleibt dazu als entfernt gekennzeichnet in der Projektdatei, solange Bilder auf ihn verweisen, und wird nicht mehr eingelesen. Wird er später wieder hinzugefügt, sind seine Entscheidungen wieder da. Der Zielordner eines Projekts ist nicht änderbar.
- **F4b** Aus einem geöffneten Projekt heraus kann man ein anderes Projekt öffnen oder ein neues anlegen (Einzelheiten in Abschnitt 4.9). Es ist immer höchstens ein Projekt geöffnet.
- **F4c** Lässt sich eine Projektdatei nicht lesen (kein gültiges JSON, unbekannte Formatversion, Verstoß gegen das JSON-Schema aus Abschnitt 8.1), wird das mit einer Meldung abgelehnt; die Datei wird nicht verändert.

### 4.2 Bilder einlesen

- **F5** Quellordner werden rekursiv einschließlich aller Unterordner durchsucht.
- **F6** Unterstützte Formate: JPEG (`.jpg`, `.jpeg`), PNG, GIF, WebP, BMP, TIFF, HEIC/HEIF. Die Erkennung erfolgt über die Dateiendung, unabhängig von Groß-/Kleinschreibung.
- **F7** Versteckte Dateien und Ordner werden ignoriert: solche, deren Name mit `.` beginnt, und unter Windows zusätzlich solche mit dem Attribut „Versteckt“.
- **F8** Reihenfolge: Quellordner in der im Projekt festgelegten Reihenfolge, darin alphabetisch nach relativem Pfad (natürliche Sortierung, also `bild2` vor `bild10`).
- **F9** Dieselbe Datei wird nur einmal aufgenommen, auch wenn sich Quellordner überschneiden.
- **F10** Werden keine Bilder gefunden, erscheint ein entsprechender Hinweis.
- **F10a** Das Einlesen läuft im Hintergrund mit Fortschrittsanzeige; die Oberfläche friert dabei nicht ein.
- **F10b** Das Einlesen lässt sich über seine Fortschrittsanzeige abbrechen. Das Projekt wird dann wieder geschlossen, denn ohne seine Bilder gibt es nichts zu zeigen; die Projektdatei mit allen bisherigen Entscheidungen bleibt unverändert, und beim nächsten Öffnen wird erneut eingelesen. Das Einlesen verändert nichts, deshalb wird beim Schließen des Fensters währenddessen nicht nachgefragt.

### 4.3 Bilder anzeigen

- **F11** Es wird immer genau ein Bild angezeigt, vollständig sichtbar und in das Fenster eingepasst (Seitenverhältnis bleibt erhalten, kleine Bilder werden nicht vergrößert).
- **F12** Die im Bild hinterlegte Ausrichtung (EXIF-Orientation) wird berücksichtigt.
- **F13** Zusätzlich sichtbar: Dateiname, Quellpfad, Position (z. B. „37 / 412“) und die aktuelle Entscheidung des Bildes.
- **F14** Kann ein Bild nicht geladen werden, erscheint ein Platzhalter mit Fehlermeldung; das Bild kann übersprungen werden, das Programm läuft weiter.

### 4.4 Entscheiden

- **F15** **Daumen hoch:** Das Bild wird als *behalten* markiert. Es wird noch nichts kopiert. Danach wird das nächste Bild angezeigt.
- **F16** **Daumen runter:** Das Bild wird als *verworfen* markiert. Es wird nichts kopiert und nichts gelöscht. Danach wird das nächste Bild angezeigt.
- **F17** Man kann vor- und zurückblättern, ohne eine Entscheidung zu treffen. Bereits entschiedene Bilder sind dabei deutlich gekennzeichnet (Rahmen und Schild; verworfene zusätzlich ausgegraut).
- **F18** Eine Entscheidung lässt sich jederzeit ändern. Auch das wirkt sich erst beim nächsten „Auswahl speichern“ auf den Zielordner aus.

### 4.5 Auswahl verfeinern

- **F19** Der Verfeinern-Modus lässt sich jederzeit ein- und ausschalten (Schritt „Verfeinern“ in der Schrittleiste, Taste `V`, Übersicht).
- **F19a** Im Modus werden nur die Bilder durchlaufen, die beim Einschalten *behalten* waren – in der üblichen Reihenfolge, mit eigener Positionsanzeige (z. B. „4 / 12“) und sichtbarem Hinweis auf den Modus.
- **F19b** Daumen runter nimmt ein Bild aus der Auswahl (*verworfen*), Daumen hoch lässt es in der Auswahl. Die Liste des Durchgangs bleibt dabei stabil, sodass man zurückblättern und eine Entscheidung korrigieren kann.
- **F19c** Am Ende des Durchgangs erscheint die Übersicht (F27). Von dort kann man speichern, erneut verfeinern (dann nur mit den noch behaltenen Bildern) oder zu allen Bildern zurückkehren. Beliebig viele Durchgänge sind möglich.

### 4.6 Auswahl speichern (Kopieren)

- **F20** Vor „Auswahl speichern“ wird kein Bild in den Zielordner kopiert. Dort liegt bis dahin nur die Projektdatei.
- **F20a** „Auswahl speichern“ gleicht den Zielordner mit der Auswahl ab: Behaltene Bilder, die noch nicht dort liegen, werden kopiert. Kopien aus einem früheren Speichern, deren Bild inzwischen nicht mehr *behalten* ist, werden entfernt. Entfernt werden nur Dateien, die PicPicker selbst kopiert hat (laut Projektdatei).
- **F20b** Die Oberfläche zeigt jederzeit, wie viele Änderungen noch nicht in den Zielordner übertragen sind, und warnt beim Beenden und beim Wechsel des Projekts davor.
- **F20c** Die Kopie ist inhaltlich identisch mit dem Original (keine Neukodierung); Änderungsdatum und Metadaten bleiben erhalten.
- **F21** Alle Kopien liegen flach im Zielordner unter ihrem ursprünglichen Dateinamen.
- **F22** Namenskonflikte: Existiert im Zielordner bereits eine Datei gleichen Namens, erhält die neue Kopie ein Suffix (`urlaub.jpg` → `urlaub_2.jpg`). Bestehende Dateien werden nie überschrieben. Der Vergleich erfolgt ohne Beachtung der Groß-/Kleinschreibung, damit sich ein Zielordner auf allen Plattformen gleich verhält.
- **F22a** Schlägt das Kopieren einzelner Bilder fehl (z. B. Datenträger voll, fehlende Rechte), werden die übrigen trotzdem kopiert. Die Fehler werden gemeldet, die betroffenen Bilder bleiben als ungespeichert markiert.
- **F22b** Das Kopieren läuft im Hintergrund mit Fortschrittsanzeige.

### 4.7 Alben zuordnen

- **F30** Der Nutzer legt eine Menge von Alben an. Jedes Album erhält einen Namen und ein großes Icon, das aus einer Auswahl gewählt wird. Alben lassen sich umbenennen, mit einem anderen Icon versehen und löschen; beim Löschen verlieren die betroffenen Bilder die Zuordnung zu diesem Album, andere Zuordnungen bleiben. „Alle“ ist fest vorhanden und kann nicht gelöscht werden. Alben gehören zum Projekt und stehen in der Projektdatei.
- **F31** Der Name eines Albums wird zum Ordnernamen: Er darf nicht leer sein, höchstens 40 Zeichen haben, keine der Zeichen `/ \ : * ? " < > |` enthalten, nicht mit einem Punkt oder Leerzeichen beginnen oder enden, kein unter Windows reservierter Gerätename sein (`CON`, `PRN`, `AUX`, `NUL`, `COM1`–`COM9`, `LPT1`–`LPT9`) und muss (ohne Beachtung der Groß-/Kleinschreibung) eindeutig sein. „Alle“ ist reserviert.
- **F32** Der Zuordnen-Modus durchläuft ausschließlich die behaltenen Bilder und beginnt beim ersten noch nicht zugeordneten. Für jedes Bild wählt man per Klick auf das Icon oder per Zifferntaste ein oder mehrere Alben oder „Alle“. Das Bild bleibt dabei stehen, damit weitere Alben gewählt werden können; weiter geht es mit „Nächstes Bild“ (`→`). Sind noch keine Alben angelegt, öffnet sich zuerst die Albenverwaltung.
- **F33** Ein Bild kann mehreren Alben zugeordnet werden. Die Wahl eines Albums fügt es hinzu; die erneute Wahl desselben Albums nimmt es wieder weg. „Kein Album“ entfernt alle Alben des Bildes auf einmal. Die zugeordneten Alben sind am Bild und an den hervorgehobenen Icons sichtbar, auch beim Zurückblättern. Daumen hoch/runter sind in diesem Modus abgeschaltet.
- **F33a** „Alle“ bedeutet: Das Bild gehört in alle Alben; wohin es kopiert wird, entscheidet man beim Finalisieren (F36a). „Alle“ steht für sich: Die Wahl von „Alle“ ersetzt die gewählten Alben, die Wahl eines Albums ersetzt „Alle“.
- **F34** Am Ende erscheint die Übersicht (F27) mit der Zahl der Bilder je Album, der Zahl noch nicht zugeordneter Bilder und der Schaltfläche „Finalisieren“.
- **F34a** In der Übersicht lässt sich jedes Album anklicken, ebenso „Alle“ und „Nicht zugeordnet“. Ein Klick zeigt nacheinander genau die behaltenen Bilder, die diesem Album zugeordnet sind, damit man die Auswahl je Album vor dem Finalisieren noch einmal ansehen kann. Die Modusanzeige nennt dabei das Album („Bilder für Nora“), der Fortschritt zählt nur diese Bilder. Zuordnungen lassen sich dabei wie gewohnt ändern (F33). Zurück führt jederzeit der Schritt „Übersicht“ in der Schrittleiste. Auch nach dem letzten Bild erscheint wieder die Übersicht; von dort führt „Alle behaltenen Bilder“ zurück zum Durchlauf über alle behaltenen Bilder. Ein Album ohne Bilder lässt sich nicht anklicken.
- **F35** Vor dem Finalisieren werden keine Unterordner geschrieben. Zuordnungen und Alben werden aber laufend in der Projektdatei gemerkt.
- **F36** **Finalisieren** legt im Zielordner je Album einen Unterordner an und kopiert jedes zugeordnete Bild aus dem Original in den Ordner jedes Albums, dem es zugeordnet ist – bei mehreren Alben also einmal je Ordner. Für Bilder mit der Zuordnung „Alle“ gilt F36a. Für Kopien gelten F20c und F22 entsprechend.
- **F36a** Gibt es behaltene Bilder mit der Zuordnung „Alle“, fragt „Finalisieren“ vor dem Kopieren, wohin sie sollen, und bietet genau zwei Möglichkeiten an (dazu „Abbrechen“):
  - **In den Ordner jedes Albums:** Jedes dieser Bilder wird in den Ordner jedes angelegten Albums kopiert; einen eigenen Ordner gibt es dann nicht. Das ist die Vorgabe bei einem neuen Projekt.
  - **In einen eigenen Ordner:** Die Bilder kommen einmal in einen zusätzlichen Unterordner (je nach Sprache `alle`, `all`, `todos`, `tous`, `tutti` oder `alla`, siehe I10) und in keinen Albumordner.

  Die Wahl wird im Projekt gemerkt (Feld `allFolder`) und beim nächsten Finalisieren als erste, mit `Enter` bestätigbare Möglichkeit angeboten. Wird sie geändert, gleicht das Finalisieren die Ordner nach F37 ab: Die Kopien am bisherigen Ort werden entfernt und am neuen angelegt. Ohne Bilder für „Alle“ wird nicht gefragt.
- **F37** Erneutes Finalisieren gleicht die Unterordner ab: Wurde eine Zuordnung hinzugefügt, entfernt, das Bild verworfen oder ein Album angelegt, umbenannt bzw. gelöscht, werden die nicht mehr passenden Kopien entfernt und fehlende angelegt; Kopien in Ordnern, denen das Bild weiterhin zugeordnet ist, bleiben unangetastet. Werden Bilder für „Alle“ in die Albumordner kopiert, folgen sie dabei der Liste der Alben: Sie kommen auch in die Ordner später angelegter Alben. Entfernt werden nur Dateien, die PicPicker selbst kopiert hat; dadurch leer gewordene Ordner früherer Alben werden gelöscht.
- **F38** Sind beim Finalisieren noch behaltene Bilder vorhanden, die in keinen Unterordner kämen, wird nachgefragt. Das sind Bilder ohne Zuordnung und – wenn „Alle“ in die Albumordner kopiert wird, aber kein Album angelegt ist – Bilder mit der Zuordnung „Alle“.
- **F39** Zuordnen und Finalisieren sind unabhängig von „Auswahl speichern“: Die flache Auswahl im Zielordner bleibt unverändert neben den Unterordnern bestehen.

### 4.8 Fortschritt, Projektstand und Abschluss

- **F23** Der Fortschritt ist jederzeit sichtbar: Anzahl gesamt, behalten, verworfen, offen. Der Projektname steht im Fenstertitel.
- **F24** Der Projektstand wird nach jeder Aktion automatisch in die Projektdatei geschrieben – Entscheidungen, Alben, Zuordnungen, die Zuordnung Original → Kopie und die zuletzt angezeigte Position. Das gilt auch für Entscheidungen, deren Bilder noch nicht kopiert sind. Ein eigenes „Projekt speichern“ gibt es nicht.
- **F25** Beim Öffnen eines Projekts werden die Quellordner neu eingelesen und mit der Projektdatei abgeglichen; fortgesetzt wird beim ersten noch offenen Bild. Inzwischen neu hinzugekommene Bilder werden als *offen* aufgenommen. Verschwundene Bilder werden übergangen; ihre Einträge bleiben in der Projektdatei erhalten, damit bereits angelegte Kopien weiterhin PicPicker zugerechnet werden.
- **F26** Nach dem letzten Bild eines Durchgangs erscheint die Übersicht (F27). Ihre Überschrift nennt, was gerade abgeschlossen wurde, und sie nennt den nächsten Schritt.
- **F27** Über dem Bild liegt eine **Schrittleiste** mit „Übersicht“ und den drei nummerierten Schritten „1 · Auswählen“, „2 · Verfeinern“ und „3 · Alben zuordnen“; rechts daneben steht „Auswahl speichern“ mit der Zahl der ungespeicherten Änderungen. Der angezeigte Schritt ist hervorgehoben. Jeder Schritt zeigt seinen Stand als Zahl und Balken: entschiedene von allen Bildern, Zahl der behaltenen Bilder (Balken: Stand des laufenden Verfeinern-Durchgangs), zugeordnete von den behaltenen Bildern. Die Schritte lassen sich in beliebiger Reihenfolge wählen; „Verfeinern“ und „Alben zuordnen“ sind deaktiviert, solange kein Bild behalten ist.
- **F27a** Die Wahl eines Schritts setzt einen laufenden Durchgang dieses Schritts dort fort, wo er verlassen wurde. Läuft keiner, beginnt „Auswählen“ beim ersten offenen Bild (ohne offene Bilder beim ersten Bild), „Verfeinern“ einen neuen Durchgang (F19a) und „Alben zuordnen“ beim ersten behaltenen Bild ohne Album (sind alle zugeordnet, beim ersten behaltenen Bild).
- **F27b** Die **Übersicht** tritt an die Stelle des Bildes und ist jederzeit erreichbar. Sie zeigt je Schritt den Stand und die zugehörigen Aktionen: Auswahl (zu offenen Bildern springen, alle Bilder ansehen), Verfeinern, Alben zuordnen (Zuordnen, Finalisieren, Bilder je Album nach F34a, Albenverwaltung) und Zielordner (Zahl der ungespeicherten Änderungen, Pfad, Auswahl speichern, Zielordner im Dateimanager des Betriebssystems öffnen). Der Durchgang bleibt dabei stehen; Vor und Zurück führen zu dem Bild zurück, von dem aus die Übersicht geöffnet wurde.

### 4.9 Projekt wechseln und später fortsetzen

- **F40** Aus einem geöffneten Projekt kann man jederzeit zu einem anderen wechseln, ohne die Anwendung zu beenden: über das Menü „Projekt“ (Neues Projekt, Projekt öffnen, Zuletzt geöffnet) oder über „Projekt schließen“, das zum Startbildschirm zurückführt.
- **F41** Der Fortschritt des laufenden Projekts muss dafür nicht eigens gespeichert werden: Er steht durch F24 bereits vollständig in der Projektdatei. Vor dem Wechsel, dem Schließen und dem Beenden stellt die Anwendung sicher, dass der letzte Stand fertig geschrieben ist; erst danach wird das andere Projekt geladen. Schlägt dieses Schreiben fehl, wird der Wechsel abgebrochen und der Fehler gemeldet.
- **F42** Ein Projekt lässt sich zu einem beliebigen späteren Zeitpunkt wieder aufnehmen – auch nach Neustart der Anwendung oder des Rechners. Alle Entscheidungen, Alben, Zuordnungen und der Stand der Kopien sind dann unverändert vorhanden; fortgesetzt wird nach F25.
- **F43** Ein unterbrochenes Projekt muss nicht abgeschlossen sein: Es darf offene Bilder, noch nicht gespeicherte Auswahländerungen und nicht finalisierte Zuordnungen enthalten. Auf noch nicht in den Zielordner übertragene Änderungen weist die Anwendung beim Wechsel hin (F20b) und bietet an, vorher „Auswahl speichern“ auszuführen; der Wechsel ist auch ohne das möglich, die Änderungen bleiben im Projekt vorgemerkt.
- **F44** Ein laufender Verfeinern- oder Zuordnen-Durchgang wird beim Wechsel beendet. Die darin getroffenen Entscheidungen und Zuordnungen bleiben erhalten; nach dem Wiederöffnen startet das Projekt in der normalen Ansicht.
- **F45** Während eines Kopiervorgangs („Auswahl speichern“ oder „Finalisieren“) ist die übrige Bedienung gesperrt; der Vorgang lässt sich über seine Fortschrittsanzeige abbrechen. Wird währenddessen das Fenster geschlossen, wird nachgefragt: abwarten oder abbrechen. Bei Abbruch bleiben bereits kopierte Bilder als kopiert verzeichnet, die übrigen als ungespeichert.
- **F46** Die Liste der zuletzt geöffneten Projekte zeigt je Projekt Name, Zielordner, Zeitpunkt der letzten Bearbeitung und Fortschritt (behalten/verworfen/offen). Projekte, deren Projektdatei nicht mehr auffindbar ist, sind als solche gekennzeichnet und lassen sich aus der Liste entfernen; die Dateien im Zielordner bleiben davon unberührt.

### 4.10 Schnellansicht ohne Projekt

- **F47** Wird die Anwendung mit dem Pfad eines Ordners gestartet, der kein Projekt enthält, zeigt sie sofort die Bilder dieses Ordners (einschließlich Unterordnern, nach den Regeln aus 4.2) – ohne Startbildschirm und ohne ein Projekt anzulegen. Wird der Pfad einer Datei übergeben, gilt der Ordner, in dem die Datei liegt; ist die Datei ein Bild, beginnt die Anzeige bei diesem Bild. Eine Datei mit der Endung `.json` gilt als Projektdatei (F1b).
- **F48** In der Schnellansicht lässt sich frei blättern (Vor, Zurück, Vollbild). Es wird nichts geschrieben: keine Projektdatei, kein Eintrag bei den zuletzt geöffneten Projekten, keine Kopie. Die Modusanzeige lautet „Schnellansicht – noch kein Projekt“. Die Schnellansicht lässt sich ohne Rückfrage verlassen.
- **F49** Sobald der Nutzer etwas tut, das einen Projektstand braucht – Behalten, Verwerfen, Verfeinern, Auswahl speichern, Alben zuordnen oder verwalten, ein Album wählen oder entfernen, Finalisieren, Quellordner bearbeiten, Zielordner öffnen –, erscheint die Seite „Neues Projekt“ mit einem erklärenden Hinweis. Der Quellordner ist bereits eingetragen; anzugeben sind nur Zielordner und Projektname (der Name folgt wie in F2 dem Zielordner). Das gilt ausnahmslos für jede solche Interaktion und unabhängig vom Weg: Schaltfläche, Menü oder Tastenkürzel. Reines Ansehen – Blättern, Vollbild, Tastenkürzel-Übersicht, Sprache wechseln – fragt nie nach einem Projekt.
- **F50** Nach dem Bestätigen wird das Projekt angelegt und geöffnet. Die Anzeige steht beim selben Bild wie zuvor; war der Auslöser eine Entscheidung (Behalten oder Verwerfen), wird sie für dieses Bild sofort ausgeführt, und es geht wie gewohnt zum nächsten Bild. Bei „Abbrechen“ kehrt die Anzeige unverändert zum selben Bild der Schnellansicht zurück. Enthält der gewählte Zielordner bereits ein Projekt, wird nach F3 dieses geöffnet; die auslösende Aktion verfällt dann.
- **F50a** Der beim Start übergebene Ordner (bei einer Datei: der Ordner, in dem sie liegt) bleibt als Quellordner vorgemerkt, bis ein Projekt geöffnet ist: Auch wenn der Nutzer „Neues Projekt“ selbst aufruft – über Menü, Tastenkürzel oder den Startbildschirm, aus der Schnellansicht heraus oder nachdem er sie geschlossen hat –, ist dieser Ordner auf der Seite „Neues Projekt“ bereits als Quellordner eingetragen. Er lässt sich dort wie jeder andere entfernen oder ergänzen.

### 4.11 Einführung und Hinweise

- **F51** Beim ersten Start ohne Pfadargument liegt über dem Fenster eine **Einführung**: eine Karte, die die drei Schritte „1 · Auswählen“, „2 · Verfeinern“ und „3 · Alben zuordnen“ mit ihren wichtigsten Tasten nennt und sagt, dass die Originale unangetastet bleiben. Sie schließt mit ihrer Schaltfläche, `Enter` oder `Esc`; darunter steht, was der Start ohnehin zeigt (F1). Einmal geschlossen, erscheint sie nicht mehr von selbst.
- **F52** Die Einführung lässt sich jederzeit über das Menü „Hilfe“ erneut öffnen. Das setzt auch die Hinweise (F53) zurück: Sie erscheinen wieder wie beim ersten Start.
- **F53** In einem Projekt begleiten **Hinweise** die ersten Schritte. Ein Hinweis ist eine Zeile unter dem Bild, die das Bild nie überdeckt, keine Eingabe verlangt und die Bedienung nicht verändert. Es erscheint höchstens ein Hinweis zugleich, und nur der, der zum Angezeigten passt: zum Entscheiden (beim Auswählen), zum Verfeinern (im Verfeinern-Durchgang), zum Zurücknehmen (sobald es eine Entscheidung zurückzunehmen gibt), zu „Auswahl speichern“ (in der Übersicht mit ungespeicherten Änderungen) und zu „Finalisieren“ (in der Übersicht nach dem Zuordnen). In der Schnellansicht (F48) gibt es keine Hinweise.
- **F54** Ein Hinweis verschwindet dauerhaft, sobald der Nutzer ihn mit „Verstanden“ bestätigt oder das Beschriebene getan hat. „Keine Hinweise mehr“ blendet alle Hinweise dauerhaft aus. Beides gilt für die Anwendung, nicht für ein einzelnes Projekt, und steht deshalb in den Einstellungen, nicht in der Projektdatei.

## 5. Bedienung

### 5.1 Gestaltungsgrundsätze

Leitlinie für Oberfläche und Steuerung: möglichst einfach und eindeutig, damit die Auswahl schnell und ohne Nachdenken über die Bedienung gelingt. Daraus folgt:

- **U1 Das Bild steht im Mittelpunkt:** Das Bild nimmt den größten Teil des Fensters ein. Alles andere ist ihm untergeordnet und überdeckt es nicht.
- **U2 Wenige, klare Bedienelemente:** In der Auswahlansicht sind dauerhaft nur die beiden Entscheidungen (👍 / 👎), Vor und Zurück, der Fortschritt sowie die Schrittleiste (F27) mit „Auswahl speichern“ sichtbar. Seltener Gebrauchtes (Projektverwaltung, Quellordner, Albenverwaltung) liegt im Menü.
- **U3 Die Hauptaktionen sind unübersehbar:** Daumen hoch und Daumen runter sind die größten Schaltflächen, immer an derselben Stelle, durch Farbe (grün / rot), Symbol und Beschriftung dreifach unterscheidbar – nie durch Farbe allein.
- **U4 Ein Tastendruck, eine Hand:** Jede Entscheidung, jedes Blättern und jede Zuordnung zu einem Album braucht genau einen Tastendruck ohne Zusatztaste. Der gesamte Durchlauf ist ohne Maus und allein mit den Pfeiltasten möglich. Ebenso ist alles vollständig mit der Maus bedienbar.
- **U5 Eine Taste, eine Bedeutung:** Jede Taste bewirkt überall dasselbe oder nichts. Keine Taste wechselt je nach Modus ihre Bedeutung (einzige Ausnahme: `Esc` nimmt zuerst zurück, was obenauf liegt – Vollbild, Tastenkürzel-Übersicht, Albenverwaltung, Projektanlage – und beendet erst dann). Aktionen, die in einem Modus nicht gelten, sind sichtbar deaktiviert und nicht ausgeblendet, damit sich die Anordnung nicht verschiebt.
- **U6 Kein Rückfragen im Fluss:** Entscheiden, Blättern und Zuordnen lösen nie einen Dialog aus. Rückfragen gibt es nur vor Schritten mit Folgen außerhalb der Anwendung oder bei drohendem Verlust (ungespeicherte Auswahl beim Verlassen, Ziel der Bilder für „Alle“ beim Finalisieren, Finalisieren mit nicht zugeordneten Bildern, Löschen eines Albums).
- **U7 Sofortige, eindeutige Rückmeldung:** Jede Eingabe zeigt innerhalb von 100 ms sichtbar Wirkung. Der Status des angezeigten Bildes ist auf einen Blick erkennbar, ohne Text lesen zu müssen (F17).
- **U8 Alles ist umkehrbar:** Jede Entscheidung und Zuordnung lässt sich rückgängig machen oder ändern (F18, `Strg/Cmd + Z`). Weil bis „Auswahl speichern“ nichts kopiert wird, kann man ohne Sorge schnell entscheiden.
- **U9 Immer klar, wo man ist:** Der aktive Schritt (Übersicht, Auswählen, Verfeinern, Alben zuordnen) ist in der Schrittleiste jederzeit deutlich hervorgehoben, ebenso sind Position und Fortschritt sichtbar. Es gibt immer genau einen erkennbaren nächsten Schritt; die Übersicht nennt ihn.
- **U10 Selbsterklärend:** Die Tastenkürzel stehen an den zugehörigen Schaltflächen. Eine Übersicht aller Kürzel ist mit `?` erreichbar. Beschriftungen verwenden durchgehend die Begriffe aus Abschnitt 3. Eine Anleitung ist zum Bedienen nicht nötig; Einführung und Hinweise (F51–F54) erleichtern den Einstieg, sind aber keine Voraussetzung.
- **U11 Kurzer Weg zum ersten Bild:** Ein neues Projekt verlangt nur Quellordner und Zielordner; alles Weitere hat Vorgaben. Vom Programmstart bis zur ersten Entscheidung sind es beim neuen Projekt höchstens drei Schritte, beim Fortsetzen eines Projekts einer. Nur beim allerersten Start kommt das Schließen der Einführung (F51) hinzu.
- **U12 Keine Einstellungen ohne Not:** Die Anwendung verhält sich ohne Konfiguration sinnvoll. Es gibt keinen Einstellungsdialog in Version 1; die einzige Wahl, die Sprache, liegt im Menü (I2).

### 5.2 Tasten und Schaltflächen

| Aktion | Tastatur | Maus |
|---|---|---|
| Behalten (Daumen hoch) | `↑`, `J` oder `Y` | Schaltfläche 👍 |
| Verwerfen (Daumen runter) | `↓` oder `N` | Schaltfläche 👎 |
| Nächstes Bild (ohne Entscheidung) | `→` oder Leertaste | Schaltfläche ▶ |
| Vorheriges Bild | `←` | Schaltfläche ◀ |
| Übersicht anzeigen | – | Schritt „Übersicht“ |
| Alle Bilder auswählen | – | Schritt „1 · Auswählen“ |
| Auswahl verfeinern (Taste: ein/aus) | `V` | Schritt „2 · Verfeinern“ |
| Auswahl speichern | `S` oder `Strg/Cmd + S` | Schaltfläche „Auswahl speichern“ |
| Alben zuordnen | – | Schritt „3 · Alben zuordnen“ |
| Bilder eines Albums ansehen | – | Klick auf das Album in der Übersicht |
| Zuordnen: Album hinzufügen oder wieder entfernen | `1` … `9` | Icon des Albums |
| Zuordnen: Alle | `0` oder `A` | Icon „Alle“ |
| Zuordnen: Bild aus allen Alben entfernen | Rücktaste | Schaltfläche „Kein Album“ |
| Finalisieren | – | Schaltfläche „Finalisieren“ |
| Letzte Entscheidung oder Zuordnung rückgängig | `Strg/Cmd + Z` | – |
| Neues Projekt | `Strg/Cmd + N` | Menü „Projekt“ / Startbildschirm |
| Projekt öffnen | `Strg/Cmd + O` | Menü „Projekt“ / Startbildschirm |
| Zuletzt geöffnetes Projekt wählen | – | Menü „Projekt“ → „Zuletzt geöffnet“ / Startbildschirm |
| Projekt schließen (zum Startbildschirm) | `Strg/Cmd + W` | Menü „Projekt“ |
| Quellordner bearbeiten | – | Menü „Projekt“ |
| Zielordner öffnen | – | Menü „Projekt“ / Übersicht |
| Sprache umstellen | – | Menü „Sprache“ |
| Vollbild ein/aus | `F` | – |
| Übersicht der Tastenkürzel | `?` | Menü „Hilfe“ |
| Einführung erneut anzeigen | – | Menü „Hilfe“ |
| Hinweis bestätigen / alle Hinweise ausblenden | – | Schaltflächen „Verstanden“ / „Keine Hinweise mehr“ |
| Version der Anwendung ablesen | – | Menü „Hilfe“ / Startbildschirm |
| Beenden | `Esc` / `Q` | Fenster schließen |

`Esc` verlässt zunächst das Vollbild bzw. schließt, was obenauf liegt (Tastenkürzel-Übersicht, Einführung, Albenverwaltung, Projektanlage); in einer Rückfrage wählt `Esc` „Abbrechen“ und `Enter` die hervorgehobene Antwort. Tastenkürzel ohne Zusatztaste gelten nur, solange kein Texteingabefeld den Fokus hat.

Nach jeder Entscheidung erscheint eine kurze visuelle Rückmeldung (grün für behalten, rot für verwerfen).

## 6. Nicht-funktionale Anforderungen

- **N1 Geschwindigkeit:** Der Wechsel zum nächsten Bild dauert bei üblichen Fotos (bis ca. 25 MP) unter 200 ms. Dazu wird das jeweils nächste Bild im Hintergrund vorgeladen und in Anzeigegröße dekodiert.
- **N2 Skalierung:** Mindestens 50.000 Bilder pro Projekt, ohne dass alle Bilder gleichzeitig im Speicher liegen. Das Schreiben der Projektdatei blockiert die Bedienung auch bei dieser Größe nicht.
- **N3 Robustheit:** Ein Absturz oder das Schließen des Fensters führt zu keinem Verlust bereits getroffener Entscheidungen. Die Projektdatei wird atomar geschrieben (erst in eine temporäre Datei im Zielordner, dann umbenannt), sodass sie nie halb geschrieben zurückbleibt.
- **N4 Plattform:** Windows, macOS und Linux werden gleichwertig unterstützt. Die Anwendung ist aus einem einzigen Quellcodestand für alle drei Plattformen baubar und verhält sich überall gleich.
- **N5 Abschottung:** Die Anwendung öffnet keine Netzwerkverbindungen und keine lauschenden Ports. Sie schreibt ausschließlich in den Zielordner des geöffneten Projekts und in ihr eigenes Einstellungsverzeichnis.
- **N6 Auslieferung:** Je Plattform entsteht ein eigenständiges Paket, das die .NET-Laufzeit enthält; auf dem Zielrechner muss nichts vorinstalliert sein.

- **N7 Code auf Englisch:** Der gesamte Quellcode ist auf Englisch verfasst (Einzelheiten in Abschnitt 9.1).
- **N8 Internationalisierung:** Die Oberfläche ist mehrsprachig angelegt. Ausgeliefert werden Deutsch, Englisch, Spanisch, Französisch, Italienisch und Schwedisch; weitere Sprachen lassen sich ergänzen, ohne Programmcode zu ändern (Einzelheiten in Abschnitt 9.2).
- **N9 Codequalität:** Der Code folgt anerkannten Best Practices der Softwareentwicklung und ist in erster Linie auf gute Lesbarkeit ausgelegt (Einzelheiten in Abschnitt 9.3).

## 7. Abgrenzung (nicht Teil von Version 1)

- Löschen oder Verschieben von Originalen
- Bildbearbeitung (Zuschneiden, Drehen, Filter)
- Videos und RAW-Formate
- Erkennung von Duplikaten oder ähnlichen Bildern
- Bewertungen mit Sternen, Schlagwörter
- Mehrere gleichzeitig geöffnete Projekte, gleichzeitiges Arbeiten mehrerer Personen an einem Projekt
- Installer, Code-Signierung und automatische Updates

## 8. Projektdatei

- **Ort und Name:** `picpicker-project.json` direkt im Zielordner. Der Zielordner steht nicht in der Datei, sondern ergibt sich aus ihrem Ablageort; ein Zielordner lässt sich deshalb samt Projekt verschieben oder umbenennen.
- **Format:** JSON, UTF-8, eingerückt und damit von Hand lesbar. Das Feld `version` kennzeichnet die Formatversion. Unbekannte Felder werden beim Lesen ignoriert und beim Schreiben nicht garantiert erhalten.
- **Pfade:** Quellordner als absolute Pfade. Bilder als Pfad relativ zu ihrem Quellordner, Kopien relativ zum Zielordner; in beiden Fällen immer mit `/` als Trenner, unabhängig von der Plattform.
- **Umfang:** Unter `images` stehen nur Bilder, die eine Entscheidung, eine Zuordnung oder eine Kopie haben. Alles, was beim Einlesen gefunden wird und dort nicht steht, ist *offen*.
- **Verschobene Quellordner:** Ist ein Quellordner beim Öffnen nicht mehr auffindbar, kann der Nutzer seinen neuen Ort angeben; die Entscheidungen bleiben dank der relativen Bildpfade erhalten.

Beispiel:

```json
{
  "format": "picpicker-project",
  "version": 2,
  "name": "Urlaub 2026",
  "allFolder": "alle",
  "createdAt": "2026-12-13T10:15:00Z",
  "modifiedAt": "2026-12-13T11:02:41Z",
  "sources": [
    { "id": "s1", "path": "/Users/alex/Bilder/Kamera" },
    { "id": "s2", "path": "/Users/alex/Bilder/Handy" }
  ],
  "names": [
    { "id": "n1", "name": "Nora", "icon": "cat" },
    { "id": "n2", "name": "Ben", "icon": "rocket" }
  ],
  "images": [
    {
      "source": "s1",
      "path": "tag1/IMG_0012.jpg",
      "decision": "keep",
      "assignedTo": ["n1", "n2"],
      "savedCopy": "IMG_0012.jpg",
      "finalCopies": ["Nora/IMG_0012.jpg", "Ben/IMG_0012.jpg"]
    },
    { "source": "s1", "path": "tag1/IMG_0013.jpg", "decision": "reject" },
    { "source": "s2", "path": "IMG_0012.jpg", "decision": "keep", "assignedTo": ["all"], "savedCopy": "IMG_0012_2.jpg" }
  ],
  "lastPosition": { "source": "s1", "path": "tag1/IMG_0014.jpg" }
}
```

| Feld | Bedeutung |
|---|---|
| `sources` | Quellordner in der Reihenfolge des Projekts, jeweils mit stabiler ID. |
| `sources[].removed` | `true`, wenn der Nutzer den Ordner aus dem Projekt entfernt hat (F4a). Fehlt das Feld, ist der Ordner aktiv. |
| `names` | Angelegte Alben mit stabiler ID, Name und Icon. Das Feld heißt aus historischen Gründen `names`. „Alle“ wird nicht aufgeführt. |
| `images[].decision` | `keep` oder `reject`. Fehlt das Feld, ist das Bild *offen*. |
| `images[].assignedTo` | Liste der IDs der Alben, denen das Bild zugeordnet ist, oder allein `all`. Fehlt das Feld, gibt es keine Zuordnung. |
| `images[].savedCopy` | Von „Auswahl speichern“ angelegte Kopie. Fehlt das Feld, existiert keine. |
| `images[].finalCopies` | Von „Finalisieren“ angelegte Kopien, eine je Unterordner. Fehlt das Feld, existiert keine. |
| `lastPosition` | Zuletzt angezeigtes Bild. |
| `allFolder` | Beim Finalisieren gewählt (F36a): Ist das Feld vorhanden, kommen Bilder für „Alle“ in diesen einen Unterordner. Fehlt es, kommen sie in den Ordner jedes Albums. |

`savedCopy` und `finalCopies` sind die Grundlage für F20a und F37: Nur dort verzeichnete Dateien gelten als von PicPicker kopiert und dürfen entfernt werden.

### 8.1 JSON-Schema

Das Format der Projektdatei ist durch ein JSON-Schema verbindlich definiert. Beispiel und Feldtabelle oben dienen der Erläuterung; bei Abweichungen gilt das Schema.

- **S1 Schema-Datei:** Das Schema liegt als `schema/picpicker-project.schema.json` im Quellcode-Repository und wird mit der Anwendung ausgeliefert. Es ist in JSON Schema Draft 2020-12 verfasst und trägt eine eindeutige `$id`.
- **S2 Vollständigkeit:** Das Schema beschreibt jedes Feld der Projektdatei mit Typ, Pflicht- oder Optional-Status und zulässigen Werten: die festen Werte von `format` und `version`, die Aufzählungen für `decision` (`keep`, `reject`), das Muster der IDs, das Zeitformat (`date-time`) sowie die Regeln für Pfade (relativ, `/` als Trenner, kein `..`).
- **S3 Dokumentation:** Jedes Feld hat im Schema einen `title` und eine `description`, die Bedeutung und Verhalten bei fehlendem Feld erklären. Das Schema enthält unter `examples` mindestens eine vollständige Beispieldatei. Damit ist das Schema zugleich die Referenzdokumentation des Formats.
- **S4 Versionierung:** Zu jeder Formatversion (`version`) gehört genau ein Schema. Eine Änderung, die bestehende Projektdateien ungültig machen würde, erhöht die Formatversion; das Schema der alten Version bleibt im Repository erhalten, solange die Anwendung diese Version noch lesen kann. Aktuell ist Version 2 (mehrere Zuordnungen je Bild; `allFolder` ist nicht mehr Pflicht). Dateien der Version 1 (`schema/picpicker-project.v1.schema.json`, eine Zuordnung je Bild) werden beim Öffnen in Version 2 überführt, dann gegen das aktuelle Schema geprüft und beim nächsten Speichern als Version 2 geschrieben.
- **S5 Erweiterbarkeit:** Zusätzliche, im Schema nicht genannte Felder sind erlaubt (`additionalProperties` ist nicht gesperrt), passend zur Regel, dass unbekannte Felder beim Lesen ignoriert werden.
- **S6 Prüfung beim Öffnen:** Eine Projektdatei, die dem Schema nicht entspricht, wird nach F4c abgelehnt. Die Meldung nennt die erste verletzte Stelle (Pfad im Dokument und Grund).
- **S7 Prüfung über das Schema hinaus:** Bedingungen, die ein JSON-Schema nicht ausdrücken kann, prüft die Anwendung zusätzlich und behandelt Verstöße wie S6: eindeutige IDs in `sources` und `names`, Verweise in `images[].source` und `images[].assignedTo` auf vorhandene IDs, `all` nur als einziger Eintrag von `assignedTo` sowie höchstens ein Eintrag je Kombination aus `source` und `path`.
- **S8 Absicherung durch Tests:** Automatisierte Tests validieren gegen das Schema: jede von der Anwendung geschriebene Projektdatei (leeres Projekt, Projekt mit Entscheidungen, Zuordnungen und Kopien), die Beispiele im Schema und das Beispiel in diesem Abschnitt. Eine Sammlung ungültiger Dateien belegt, dass das Schema Fehler erkennt.

## 9. Technische Umsetzung

- **Sprache und Laufzeit:** C# auf .NET 10 (LTS).
- **Oberfläche:** Avalonia UI. Es läuft mit derselben Codebasis nativ unter Windows, macOS und Linux; .NET MAUI und WPF scheiden aus, weil sie Linux nicht unterstützen. Aufbau nach MVVM.
- **Projektmappe:**
  - `PicPicker.Core` – Projektmodell, Projektdatei, Einlesen, Abgleich und Kopieren. Ohne Abhängigkeit zur Oberfläche und vollständig automatisiert testbar.
  - `PicPicker.App` – Avalonia-Oberfläche.
  - `PicPicker.Tests` – Tests mit xUnit für `PicPicker.Core` und für die ViewModels und Ansichten von `PicPicker.App`, insbesondere für die Abnahmekriterien aus Abschnitt 10 und die Schema-Prüfungen aus Abschnitt 8.1.
- **Projektdatei:** Lesen und Schreiben mit `System.Text.Json`. Die Validierung gegen das JSON-Schema (Abschnitt 8.1) erfolgt mit JsonSchema.Net, festgelegt auf Version 8.0.5 – die letzte unter reiner MIT-Lizenz; ab 9.0 liegt den Paketen eine zusätzliche Vereinbarung über eine Wartungsgebühr bei, die angenommen werden müsste. das Schema ist als eingebettete Ressource in `PicPicker.Core` enthalten, sodass zur Laufzeit keine Datei nachgeladen werden muss.
- **Bilddekodierung:** JPEG, PNG, GIF, WebP und BMP über die in Avalonia enthaltene Skia-Anbindung. HEIC/HEIF und TIFF werden über Magick.NET nur für die Anzeige umgewandelt (kopiert wird immer das Original). Magick.NET ist auf Version 14.17.2 festgelegt, weil die Pakete ab 15.0 keine Bibliothek für Intel-Macs (`osx-x64`) mehr enthalten. Bilder werden für die Anzeige auf höchstens 3200 Pixel Kantenlänge verkleinert dekodiert. Die EXIF-Ausrichtung wird beim Dekodieren angewendet.
- **Dateidialoge und Dateimanager:** Ordner- und Dateiauswahl über die nativen Dialoge der jeweiligen Plattform (Avalonia `StorageProvider`).
- **Einstellungen außerhalb des Projekts:** Liste der zuletzt geöffneten Projekte und Fensterzustand im Einstellungsverzeichnis des Nutzers (`%AppData%\PicPicker`, `~/Library/Application Support/PicPicker`, `~/.config/PicPicker`).
- **Bauen:** `dotnet build` zum Entwickeln; Auslieferung je Plattform mit `dotnet publish -c Release -r <RID> --self-contained`. Ziel-RIDs: `win-x64`, `win-arm64`, `osx-arm64`, `osx-x64`, `linux-x64`, `linux-arm64`. Unter macOS wird das Ergebnis als `.app`-Bundle verpackt. Das Skript `scripts/publish.sh <RID>` erledigt beides. `scripts/build-all.sh` baut die Pakete aller Ziel-RIDs in einem Container (Podman oder Docker, beschrieben in `scripts/container/Containerfile`), sodass auf dem Baurechner kein .NET SDK nötig ist, und legt sie samt Archiven und Windows-Installern in `publish/` ab.
- **Version:** Die Anwendung trägt eine Versionsnummer nach [Semantic Versioning 2.0.0](https://semver.org) der Form `Haupt.Neben.Patch`, wahlweise mit Vorabkennung (z. B. `2.0.0-beta.1`), beginnend mit 1.0.0. Jede Änderung an der Anwendung erhöht sie im selben Commit: die Hauptversion, wenn etwas, worauf sich Nutzer verlassen, nicht mehr wie bisher funktioniert (entfernte Funktion oder Plattform, Projektdateien der Vorversion nicht mehr lesbar); die Nebenversion, wenn etwas hinzukommt und alles Bisherige weiter funktioniert; die Patch-Version bei Fehlerbehebungen und Änderungen ohne neue Funktion. Änderungen, die den Nutzer nicht erreichen (Tests, Dokumentation, Skripte, CI), erhöhen sie nicht. `scripts/version.sh` erhöht die Nummer und prüft – in der CI und im Commit-Hook –, dass keine Änderung an der Anwendung ohne höhere Version bleibt. Sie ist an genau einer Stelle festgelegt (`<Version>` in `Directory.Build.props`); von dort übernehmen sie die Anwendung selbst, das macOS-Bundle (`Info.plist`) und der Windows-Installer. Die Anwendung zeigt sie auf dem Startbildschirm und im Menü „Hilfe“ an. Sie ist unabhängig von der Formatversion der Projektdatei (Abschnitt 8).
- **Finder-Kontextmenü (macOS):** `scripts/install-macos.sh` kopiert das `.app`-Bundle nach `/Applications` und installiert die Schnellaktion „In PicPicker öffnen“ (`packaging/macos/Open in PicPicker.workflow`) nach `~/Library/Services`. Sie erscheint im Finder im Kontextmenü eines Ordners und startet die Anwendung mit diesem Ordner als Argument (F1b); bei mehreren gewählten Ordnern je ein Fenster.

### 9.1 Sprache des Codes

- **C1** Englisch ist die Sprache für alles, was im Repository geschrieben wird: Bezeichner (Namensräume, Typen, Methoden, Variablen), Kommentare und XML-Dokumentation, Datei- und Ordnernamen, Testnamen, Commit-Nachrichten, README und Entwicklerdokumentation. Das README gibt es zusätzlich als Übersetzung in jeder weiteren Sprache der Oberfläche (`README.<Sprache>.md`); das englische `README.md` ist die Vorlage.
- **C2** Ebenfalls Englisch und nicht übersetzt sind alle technischen Texte: Log-Ausgaben, Texte von Ausnahmen, die Schlüssel der Übersetzungen, die Feldnamen und Werte der Projektdatei sowie `title` und `description` im JSON-Schema.
- **C3** Deutsche Texte stehen ausschließlich in den deutschen Sprachressourcen (Abschnitt 9.2) und in dieser Spezifikation. Die in der Spezifikation verwendeten deutschen Begriffe (Abschnitt 3) werden im Code einheitlich englisch benannt: Projekt → *project*, Quellordner → *source folder*, Zielordner → *target folder*, Entscheidung → *decision* (*open*, *keep*, *reject*), Verfeinern → *refine*, Auswahl speichern → *save selection*, Album → *recipient*, Zuordnung → *assignment*, Finalisieren → *finalize*.

### 9.2 Internationalisierung

- **I1 Sprachen:** Ausgeliefert werden Deutsch, Englisch, Spanisch, Französisch, Italienisch und Schwedisch. Englisch ist die Basissprache und der Rückfall: Fehlt eine Übersetzung in einer anderen Sprache, erscheint der englische Text.
- **I2 Sprachwahl:** Beim ersten Start richtet sich die Sprache nach der Sprache des Betriebssystems; wird diese nicht angeboten, gilt Englisch. Über das Menü „Sprache“ lässt sie sich jederzeit umstellen. Die Umstellung wirkt sofort und ohne Neustart; ein geöffnetes Projekt bleibt dabei geöffnet. Die Wahl wird in den Einstellungen der Anwendung gemerkt, nicht im Projekt.
- **I3 Keine festen Texte im Code:** Jeder für den Nutzer sichtbare Text – Beschriftungen, Menüs, Dialoge, Meldungen, Fehlermeldungen, Tooltips, Zusammenfassungen, Fenstertitel – stammt aus den Sprachressourcen und wird über einen Schlüssel angesprochen. Das gilt auch für Meldungen, die in `PicPicker.Core` entstehen: Der Kern liefert Fehlerart und Parameter, die Oberfläche bildet daraus den übersetzten Text.
- **I4 Ablage:** Eine Ressourcendatei je Sprache (`Strings.resx` für Englisch, `Strings.de.resx` für Deutsch, entsprechend `es`, `fr`, `it` und `sv`) in `PicPicker.App`. Eine weitere Sprache entsteht durch Hinzufügen einer weiteren Datei (`Strings.<Sprachcode>.resx`); sie erscheint dann von selbst im Menü „Sprache“. Änderungen am Programmcode sind dafür nicht nötig.
- **I5 Platzhalter und Mehrzahl:** Texte mit veränderlichen Teilen verwenden benannte Platzhalter statt zusammengesetzter Satzteile, damit die Wortstellung je Sprache frei ist. Mehrzahlformen sind je Sprache eigene Einträge („1 Bild“ / „12 Bilder“), sodass auch Sprachen mit mehr als zwei Formen abbildbar sind.
- **I6 Zahlen und Datum:** Zahlen, Datums- und Zeitangaben werden in der Oberfläche nach den Regeln der gewählten Sprache dargestellt. In der Projektdatei bleiben sie unabhängig von der Sprache einheitlich (ISO 8601, Abschnitt 8).
- **I7 Platz für längere Texte:** Die Oberfläche kommt mit unterschiedlich langen Texten zurecht; Beschriftungen werden nicht abgeschnitten, auch wenn eine Übersetzung rund 40 % länger ist als die englische.
- **I8 Tastenkürzel sind sprachunabhängig:** Die Tasten aus Abschnitt 5.2 gelten in jeder Sprache unverändert (U5). Für „Behalten“ gilt neben `J` auch `Y`, damit das Kürzel im Deutschen wie im Englischen eingängig ist.
- **I9 Projekte sind sprachunabhängig:** Eine Projektdatei lässt sich in jeder Oberflächensprache öffnen und enthält keine übersetzten Texte der Anwendung. Vom Nutzer vergebene Texte (Projektname, Namen der Alben) werden nie übersetzt. Icons werden über sprachneutrale Kennungen gespeichert.
- **I10 „Alle“:** Die Bezeichnung „Alle“ in der Oberfläche folgt der gewählten Sprache; in der Projektdatei steht dafür sprachunabhängig `all`. Wird beim Finalisieren ein eigener Ordner gewählt (F36a), erhält er seinen Namen in der dann gewählten Sprache (`alle`, `all`, `todos`, `tous`, `tutti` bzw. `alla`); der Name steht im Feld `allFolder` und bleibt danach unverändert, auch beim Umstellen der Sprache. Als Name eines Albums reserviert (F31) sind die Bezeichnung in allen ausgelieferten Sprachen und der Ordnername des Projekts.
- **I11 Absicherung durch Tests:** Automatisierte Tests stellen sicher, dass jede Sprache dieselben Schlüssel und in jedem Text dieselben Platzhalter enthält wie die Basissprache und dass kein Text leer ist.

### 9.3 Codequalität und Lesbarkeit

Der Code folgt anerkannten Best Practices der Softwareentwicklung. Oberstes Ziel ist Lesbarkeit: Wer C# beherrscht, das Projekt aber nicht kennt, soll jede Datei ohne Erklärung verstehen können. Im Zweifel hat verständlicher Code Vorrang vor kürzerem oder trickreicherem.

**Lesbarkeit**

- **Q1 Sprechende Namen:** Namen sagen, was etwas ist oder tut, und verwenden durchgehend die Fachbegriffe aus Abschnitt 9.1 (C3). Keine Abkürzungen außer allgemein üblichen, keine Namen wie `data`, `helper` oder `manager` ohne Aussage.
- **Q2 Kleine Einheiten mit einer Aufgabe:** Jede Klasse und jede Methode hat genau eine klar benennbare Aufgabe. Methoden bleiben auf einer Abstraktionsebene und sind in der Regel kürzer als eine Bildschirmseite; tief verschachtelte Bedingungen werden durch frühe Rückgaben oder benannte Hilfsmethoden aufgelöst.
- **Q3 Einfach vor clever:** Es wird die einfachste Lösung gewählt, die die Anforderung erfüllt. Keine Abstraktionen, Schnittstellen oder Erweiterungspunkte auf Vorrat; keine Optimierung ohne gemessenen Bedarf (N1 und N2 sind der Maßstab).
- **Q4 Kommentare erklären das Warum:** Der Code erklärt sich selbst; Kommentare stehen nur dort, wo eine Absicht, eine Einschränkung oder eine nicht offensichtliche Entscheidung festzuhalten ist. Öffentliche Typen und Methoden von `PicPicker.Core` haben XML-Dokumentation. Kein auskommentierter und kein unbenutzter Code.
- **Q5 Keine magischen Werte:** Zahlen und Zeichenketten mit Bedeutung (Dateinamen, Grenzwerte, Dateiendungen) sind benannte Konstanten an einer Stelle.
- **Q6 Einheitlicher Stil:** Es gelten die .NET-Konventionen von Microsoft für Benennung und Formatierung. Sie sind in einer `.editorconfig` im Repository festgelegt und werden mit `dotnet format` durchgesetzt. Ein Typ je Datei, der Dateiname entspricht dem Typnamen.

**Aufbau**

- **Q7 Klare Schichten:** Fachlogik liegt ausschließlich in `PicPicker.Core` und kennt weder Avalonia noch Sprachressourcen. Die Oberfläche folgt MVVM: Views enthalten keine Logik, ViewModels keinen Zugriff auf Dateisystem oder Bildschirm-Elemente. Abhängigkeiten zeigen immer nur von der Oberfläche zum Kern. Architekturtests (ArchUnitNET, `tests/PicPicker.Tests/Architecture`) prüfen diese Regeln am übersetzten Code.
- **Q8 Abhängigkeiten von außen:** Klassen erhalten ihre Abhängigkeiten über den Konstruktor. Zugriffe auf Dateisystem und Uhrzeit laufen über schmale Schnittstellen, damit die Logik ohne echte Dateien testbar ist. Kein veränderlicher globaler Zustand, keine Service-Locator.
- **Q9 Unveränderlich, wo möglich:** Datenobjekte sind bevorzugt unveränderlich (`record`, `readonly`, `init`). Der veränderliche Projektstand liegt an genau einer Stelle und wird nur über benannte Operationen geändert (z. B. „Entscheidung setzen“), nie durch direktes Schreiben von außen.
- **Q10 Keine Dopplungen:** Jede Regel ist genau einmal umgesetzt – etwa die Namensregeln aus F31, die Konfliktbehandlung aus F22 und der Abgleich aus F20a/F37, den „Auswahl speichern“ und „Finalisieren“ gemeinsam nutzen.

**Zuverlässigkeit**

- **Q11 Strenge Compiler-Einstellungen:** Nullable-Referenztypen sind in allen Projekten eingeschaltet. Die .NET-Analyzer laufen mit dem vollständigen Regelsatz, ergänzt um Analyzer für `async`/`await` und um eine Liste verbotener APIs (`src/BannedSymbols.txt`); Warnungen gelten als Fehler. Regeln, die nicht passen, sind in der `.editorconfig` mit Begründung abgeschaltet; an einzelnen Stellen unterdrückte Warnungen sind die Ausnahme und an Ort und Stelle begründet.
- **Q12 Saubere Fehlerbehandlung:** Ausnahmen werden nur dort gefangen, wo sinnvoll reagiert werden kann, und nie stillschweigend verschluckt. Erwartbare Fehler (Datei nicht lesbar, Datenträger voll, ungültige Projektdatei) sind als Ergebnisse modelliert, die der Aufrufer behandeln muss; Ausnahmen bleiben Programmfehlern und Unerwartetem vorbehalten. Eingaben von außen – Projektdatei, Pfade, Nutzereingaben – werden an der Grenze geprüft. Unerwartete Fehler gehen nie spurlos verloren: Sie werden in der Protokolldatei `picpicker.log` neben der Einstellungsdatei festgehalten und dem Nutzer gemeldet. Die Anwendung läuft danach weiter, weil jede Entscheidung bereits gespeichert ist (F24).
- **Q13 Nebenläufigkeit:** Alles, was länger dauern kann (Einlesen, Dekodieren, Kopieren, Schreiben der Projektdatei), läuft asynchron mit `async`/`await` abseits des Oberflächen-Threads und ist über `CancellationToken` abbrechbar. Kein blockierendes Warten (`.Result`, `.Wait()`) und kein `async void`. Arbeit, auf deren Ende niemand wartet, gibt einen Fehler an die Fehlermeldung nach Q12 weiter, statt ihn zu verlieren.
- **Q14 Ressourcen:** Alles, was freigegeben werden muss (Datenströme, Bilder), wird deterministisch mit `using` freigegeben.
- **Q15 Abhängigkeiten sparsam:** Fremdbibliotheken nur, wo sie deutlich Aufwand sparen; jede ist in dieser Spezifikation oder in der Entwicklerdokumentation (`DEVELOPMENT.md`) mit Zweck genannt. Versionen sind zentral festgelegt.

**Tests und Absicherung**

- **Q16 Automatisierte Tests:** Jede funktionale Anforderung, die `PicPicker.Core` betrifft, und jedes dort prüfbare Abnahmekriterium ist durch mindestens einen automatisierten Test abgedeckt. ViewModels sind ohne Oberfläche testbar und für die Abläufe Entscheiden, Verfeinern, Zuordnen und Projektwechsel getestet.
- **Q17 Lesbare Tests:** Ein Test prüft ein Verhalten, sein Name beschreibt es, und sein Aufbau folgt Vorbereiten – Ausführen – Prüfen. Tests arbeiten mit temporären Ordnern, hängen nicht voneinander ab und laufen auf allen drei Plattformen.
- **Q18 Ein Befehl prüft alles:** `dotnet build`, `dotnet test` und `dotnet format --verify-no-changes` laufen ohne Fehler und ohne Warnungen durch. Eine CI-Konfiguration im Repository führt genau diese Schritte unter Windows, macOS und Linux aus und misst die Testabdeckung, die einen festgelegten Anteil nicht unterschreiten darf. Build, Formatprüfung und Architekturtests laufen mit `scripts/check.sh` auch vor jedem Commit (Pre-Commit-Hook). Die genauen Versionen aller Pakete stehen in `packages.lock.json`; CI stellt genau diese wieder her.
- **Q19 Dokumentierter Einstieg:** Das README richtet sich an Anwender: Es beschreibt, was die Anwendung tut, wie man sie installiert und bedient. Die Entwicklerdokumentation (`DEVELOPMENT.md`) beschreibt in wenigen Schritten Bauen, Testen und Starten sowie den Aufbau der Projektmappe.

## 10. Abnahmekriterien

1. Mit zwei Quellordnern samt Unterordnern werden alle unterstützten Bilder genau einmal und in der festgelegten Reihenfolge angezeigt.
2. Nach Daumen hoch liegt noch keine Kopie im Zielordner. Erst nach „Auswahl speichern“ liegt für jedes behaltene Bild eine bytegleiche Kopie dort, für verworfene keine.
3. Wird eine bereits gespeicherte Entscheidung von *behalten* auf *verworfen* geändert, ist die Kopie nach dem nächsten Speichern wieder entfernt.
4. Zwei behaltene Bilder mit gleichem Dateinamen aus verschiedenen Ordnern liegen beide im Zielordner.
5. Nach Abbruch, Neustart und erneutem Öffnen des Projekts wird beim ersten offenen Bild fortgesetzt; alle früheren Entscheidungen sind erhalten.
6. Die Quellordner sind nach vollständiger Bearbeitung eines Projekts unverändert.
7. Eine defekte Bilddatei unterbricht den Durchlauf nicht.
8. Im Verfeinern-Modus erscheinen ausschließlich die behaltenen Bilder; nach dem Aussortieren einzelner Bilder und „Auswahl speichern“ liegen nur die verbliebenen im Zielordner.
9. Nach dem Zuordnen liegt vor „Finalisieren“ kein Unterordner im Zielordner. Danach existiert ein Ordner pro Album – und der Ordner für „Alle“, falls beim Finalisieren gewählt –, und jedes zugeordnete Bild liegt bytegleich genau in den Ordnern der Alben, denen es zugeordnet ist – ein mehreren Alben zugeordnetes Bild in jedem dieser Ordner, ein „Alle“ zugeordnetes Bild je nach Wahl in jedem Albumordner oder nur im Ordner für „Alle“.
10. Wird eine Zuordnung nach dem Finalisieren geändert, liegt das Bild nach erneutem Finalisieren nur noch in den Ordnern der aktuell zugeordneten Alben.
11. Beim ersten Start wird nach einem neuen Projekt gefragt. Nach Auswahl von drei Quellordnern und einem Zielordner liegt im Zielordner die Datei `picpicker-project.json`; sie ist gültiges JSON und führt alle drei Quellordner auf.
12. Nach jeder Entscheidung und jeder Zuordnung gibt die Projektdatei den aktuellen Stand wieder, ohne dass der Nutzer etwas speichern muss.
13. Zwei Projekte mit unterschiedlichen Zielordnern lassen sich abwechselnd öffnen, ohne die Anwendung zu beenden; jedes zeigt seinen eigenen Stand.
13a. Ein Projekt mit offenen Bildern, ungespeicherten Auswahländerungen und nicht finalisierten Zuordnungen wird verlassen und nach einem Neustart der Anwendung wieder geöffnet: Entscheidungen, Zuordnungen und die Zahl der ungespeicherten Änderungen sind dieselben wie beim Verlassen.
14. Im Repository liegt das JSON-Schema der Projektdatei mit Beschreibung jedes Feldes. Jede von der Anwendung geschriebene Projektdatei ist gegen dieses Schema gültig.
15. Eine Projektdatei, die dem Schema widerspricht (z. B. `decision` mit unbekanntem Wert oder fehlendes `sources`), wird beim Öffnen mit einer Meldung abgelehnt und bleibt unverändert.
16. Ein vollständiger Durchlauf – alle Bilder entscheiden, verfeinern, Auswahl speichern – gelingt ausschließlich mit der Tastatur und ebenso ausschließlich mit der Maus. Beim Entscheiden und Blättern erscheint dabei kein Dialog.
17. Eine Person, die die Anwendung nicht kennt, legt ohne Anleitung ein Projekt an und trifft die ersten Entscheidungen; die Tastenkürzel sind an den Schaltflächen ablesbar.
17a. Beim ersten Start liegt die Einführung über dem Fenster; nach dem Schließen erscheint sie bei weiteren Starts nicht mehr, lässt sich aber über das Menü „Hilfe“ öffnen. Im ersten Projekt steht unter dem Bild der Hinweis zum Entscheiden; nach der ersten Entscheidung ist er verschwunden und kommt auch nach einem Neustart nicht wieder. Nach „Keine Hinweise mehr“ erscheint kein Hinweis mehr, bis die Einführung erneut geöffnet wird.
18. Die Oberfläche lässt sich im laufenden Betrieb zwischen den ausgelieferten Sprachen umstellen; danach erscheint kein Text mehr in einer anderen Sprache, und das geöffnete Projekt bleibt unverändert geöffnet.
19. Ein auf Deutsch angelegtes und finalisiertes Projekt lässt sich mit englischer Oberfläche öffnen und erneut finalisieren, ohne dass sich im Zielordner etwas ändert; insbesondere entsteht kein zweiter Ordner für „Alle“.
20. Nach Hinzufügen einer weiteren Sprachdatei erscheint die Sprache im Menü, ohne dass Programmcode geändert wurde; fehlende Texte erscheinen auf Englisch.
21. Der Quellcode enthält keine deutschen Bezeichner oder Kommentare und keine für den Nutzer sichtbaren Texte außerhalb der Sprachressourcen.
22. `dotnet build`, `dotnet test` und `dotnet format --verify-no-changes` laufen unter Windows, macOS und Linux ohne Fehler und ohne Warnungen durch.
23. `PicPicker.Core` hat keine Abhängigkeit zu Avalonia; jedes dort prüfbare Abnahmekriterium ist durch einen automatisierten Test belegt.
23a. Ein Start mit einem Ordner- oder Bildpfad als Argument zeigt die Bilder des Ordners, ohne dass irgendwo eine Datei entsteht. Die erste Entscheidung öffnet die Projektanlage mit eingetragenem Quellordner; nach Angabe des Zielordners ist die Entscheidung für das angezeigte Bild in der neuen Projektdatei gespeichert.
24. Die Anwendung lässt sich aus demselben Quellcodestand für Windows, macOS und Linux bauen und startet auf jeder der drei Plattformen ohne vorinstallierte Laufzeitumgebung, ohne Browser und ohne Container.

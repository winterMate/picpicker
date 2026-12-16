# PicPicker

[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · **Svenska**

[![CI](https://github.com/winterMate/picpicker/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/winterMate/picpicker/actions/workflows/ci.yml?query=branch%3Amain)
[![Senaste versionen](https://img.shields.io/github/v/release/winterMate/picpicker?label=release)](https://github.com/winterMate/picpicker/releases/latest)
[![Licens: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

PicPicker är ett skrivbordsprogram för att snabbt sortera ut bilder. Det visar bilderna i dina
mappar en i taget: tummen upp behåller en bild, tummen ned ratar den. Bilderna du behåller
kopieras till en mapp som du väljer och kan sedan fördelas på album, som vart och ett blir en
undermapp.

![En behållen bild, med stegen ovanför och tummen ned och tummen upp nedanför](docs/screenshots/select.jpg)

- **Dina original ändras aldrig.** PicPicker läser dem bara och gör kopior.
- **Allt stannar på din dator.** Inget konto, inget moln och ingen uppladdning.
- **En tangent per bild.** Piltangenterna räcker för att gå igenom hundratals bilder.
- **Sluta när du vill.** Varje beslut sparas direkt; fortsätt senare där du slutade.

Programmet finns för Windows, macOS och Linux och talar engelska, tyska, spanska, franska,
italienska och svenska.

## Installera

Hämta filen för din dator från
[senaste versionen](https://github.com/winterMate/picpicker/releases/latest). Inget annat
behöver installeras.

| System | Fil | Gör så här |
|---|---|---|
| Windows | `PicPicker-…-win-x64-setup.exe` | Kör installationsprogrammet. Det kräver inga administratörsrättigheter och lägger, om du låter alternativet vara på, till ”Öppna i PicPicker” i högerklicksmenyn för mappar. |
| Windows, utan installation | `PicPicker-…-win-x64.zip` | Packa upp var som helst och starta `PicPicker.exe`. |
| macOS, Apple Silicon (M1 och senare) | `PicPicker-…-osx-arm64.zip` | Packa upp och flytta `PicPicker.app` till ”Appar”. |
| macOS, Intel | `PicPicker-…-osx-x64.zip` | Likadant. |
| Linux | `PicPicker-…-linux-x64.tar.gz` | Packa upp och starta `PicPicker` i mappen `PicPicker`. |

För Windows och Linux på ARM-processorer tar du filerna med `arm64` i namnet.

PicPicker är inte signerat med ett certifikat från Microsoft eller Apple, så båda systemen
frågar före första starten:

- **Windows** visar ”Windows skyddade datorn”. Välj ”Mer information” och sedan ”Kör ändå”.
- **macOS** säger att programmet inte kunde verifieras. Öppna Systeminställningar, gå till
  ”Integritet och säkerhet”, rulla nedåt och välj ”Öppna ändå” bredvid PicPicker. Det behövs
  bara en gång.
- **Linux** behöver biblioteket `libfontconfig1`, som redan finns på de flesta skrivbordssystem.

## Så fungerar det

Arbetet är ordnat i **projekt**. Ett projekt är en lista med källmappar, där dina bilder finns,
och en målmapp, dit bilderna du behåller hamnar. Välj ”Nytt projekt”, lägg till mapparna, så
visar PicPicker den första bilden. Du kan också starta PicPicker med en mapp för att bara titta
igenom den; programmet frågar efter ett projekt så snart du behåller eller ratar något.

Ovanför bilden finns de tre stegen. Du kan växla mellan dem när som helst.

Första gången du startar PicPicker visar en kort introduktion de här stegen, och tips under
bilden följer med dina första beslut. Ett tips försvinner när du har gjort det som det beskriver
eller valt ”Uppfattat”; ”Visa inga fler tips” stänger av alla. ”Hjälp” → ”Introduktion” visar
introduktionen igen och tar tillbaka tipsen.

### 1 · Välj

Gå igenom alla bilder och bestäm: tummen upp behåller en bild, tummen ned ratar den. Använd
knapparna, eller `↑` och `↓` på tangentbordet. `→` hoppar över en bild utan att bestämma, `←` går
tillbaka, och varje beslut kan ändras senare.

### 2 · Förfina

Behöll du för många bilder? När du förfinar visas bara de behållna bilderna igen, så att du kan
ta bort de svagare. Upprepa så ofta du vill.

**Spara urval** kopierar sedan de behållna bilderna till målmappen. Om du ändrar dig senare och
sparar igen lägger PicPicker till och tar bort kopior så att allt stämmer. Det tar bara bort
kopior som det självt har gjort.

### 3 · Lägg i album

Skapa album, vart och ett med ett namn och en ikon: ett för varje person som ska få bilder,
eller ”Fotobok”, ”Utskrifter”, ”Kalender”. Gå sedan igenom de behållna bilderna och lägg var och
en i ett eller flera album med ett klick eller med siffertangenterna. ”Alla” markerar en bild
som hör hemma i varje album.

![En behållen bild med albumen Nora, Ben och Alla att välja mellan](docs/screenshots/assign.jpg)

**Slutför** skapar en undermapp för varje album i målmappen och kopierar bilderna dit. Precis
som sparandet kan det upprepas efter ändringar.

### Översikt

Översikten visar hur långt du har kommit i varje steg, vad nästa steg är och hur många bilder
varje album har. Ett klick på ett album visar bara dess bilder.

![Översikten med de tre stegen, albumen och målmappen](docs/screenshots/overview.png)

## Kortkommandon

Allt går att göra med musen, men tangentbordet är snabbare. Tryck på `?` i programmet för hela
listan.

| Åtgärd | Tangent |
|---|---|
| Behåll (tummen upp) | `↑`, `J` eller `Y` |
| Rata (tummen ned) | `↓` eller `N` |
| Nästa bild, utan att bestämma | `→` eller Blanksteg |
| Föregående bild | `←` |
| Förfina urvalet, på/av | `V` |
| Spara urval | `S` |
| Lägg i ett album, eller ta bort igen | `1` … `9` |
| Markera för ”Alla” | `0` eller `A` |
| Ta bort ur alla album | Backsteg |
| Ångra det senaste beslutet eller albumvalet | `Ctrl + Z` (macOS: `Cmd + Z`) |
| Helskärm, på/av | `F` |
| Visa kortkommandona | `?` |
| Avsluta | `Esc` eller `Q` |

## Bra att veta

- **Bildformat:** JPEG, PNG, GIF, WebP, BMP, TIFF och HEIC/HEIF. Videor och RAW-filer visas
  inte.
- **Undermappar** till källmapparna tas med.
- **Filnamnen** behålls som de är. Om två behållna bilder har samma namn får den andra kopian
  ett tillägg, till exempel `holiday_2.jpg`; ingenting skrivs någonsin över.
- **Projektet** är filen `picpicker-project.json` i målmappen. Den innehåller alla beslut och
  album, så en målmapp kan flyttas eller säkerhetskopieras tillsammans med sitt projekt.
- **Språket** följer ditt system vid första starten och kan ändras när som helst i menyn
  ”Språk”.
- **Om något går fel** som PicPicker inte hade räknat med säger programmet det och antecknar
  detaljerna i filen `picpicker.log`: i `%AppData%\PicPicker` på Windows, i
  `~/Library/Application Support/PicPicker` på macOS och i `~/.config/PicPicker` på Linux. Dina
  beslut sparas i samma ögonblick som du fattar dem, så ingenting går förlorat. Bifoga gärna
  filen när du rapporterar ett problem.

## Licens

PicPicker är fri programvara med öppen källkod, publicerad under [MIT-licensen](LICENSE). Det
innehåller programvara från andra, som listas med sina licenser i
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) (på engelska).

## Utveckling

Hur PicPicker byggs, testas och paketeras, och hur kodförrådet är upplagt, beskrivs i
[DEVELOPMENT.md](DEVELOPMENT.md) (på engelska). Den fullständiga specifikationen (på tyska) finns
i [SPEC.md](SPEC.md).

# PicPicker

**English** · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Svenska](README.sv.md)

[![CI](https://github.com/winterMate/picpicker/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/winterMate/picpicker/actions/workflows/ci.yml?query=branch%3Amain)
[![Latest release](https://img.shields.io/github/v/release/winterMate/picpicker?label=release)](https://github.com/winterMate/picpicker/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

PicPicker is a desktop application for sorting out pictures quickly. It shows the pictures from
your folders one at a time: thumbs up keeps a picture, thumbs down rejects it. The pictures you
keep are copied into a folder of your choice and can then be sorted into albums, each of which
becomes a subfolder.

![A picture that was kept, with the steps above it and thumbs down and thumbs up below](docs/screenshots/select.jpg)

- **Your originals are never changed.** PicPicker only reads them and makes copies.
- **Everything stays on your computer.** There is no account, no cloud and no upload.
- **One key per picture.** The arrow keys are enough to go through hundreds of pictures.
- **Stop whenever you like.** Every decision is saved at once; continue later where you left off.

It runs on Windows, macOS and Linux and speaks English, German, Spanish, French, Italian and
Swedish.

## Install

Download the file for your computer from the
[latest release](https://github.com/winterMate/picpicker/releases/latest). Nothing else needs to
be installed.

| System | File | What to do |
|---|---|---|
| Windows | `PicPicker-…-win-x64-setup.exe` | Run the installer. It needs no administrator rights and, if you leave the option on, adds "Open in PicPicker" to the right-click menu of folders. |
| Windows, without installing | `PicPicker-…-win-x64.zip` | Unpack it anywhere and start `PicPicker.exe`. |
| macOS, Apple silicon (M1 and later) | `PicPicker-…-osx-arm64.zip` | Unpack it and move `PicPicker.app` into "Applications". |
| macOS, Intel | `PicPicker-…-osx-x64.zip` | The same. |
| Linux | `PicPicker-…-linux-x64.tar.gz` | Unpack it and start `PicPicker` in the folder `PicPicker`. |

For Windows and Linux on ARM processors, take the files with `arm64` in their name.

PicPicker is not signed with a certificate from Microsoft or Apple, so both systems ask before
the first start:

- **Windows** shows "Windows protected your PC". Choose "More info", then "Run anyway".
- **macOS** says that the application could not be verified. Open System Settings, go to
  "Privacy & Security", scroll down and choose "Open Anyway" next to PicPicker. This is needed
  once.
- **Linux** needs the library `libfontconfig1`, which most desktop systems already have.

## How it works

Work is organised in **projects**. A project is a list of source folders, where your pictures
are, and one target folder, where the pictures you keep go. Choose "New project", add the
folders, and PicPicker shows the first picture. You can also start PicPicker with a folder to
just look through it; it asks for a project as soon as you keep or reject something.

Above the picture are the three steps. You can switch between them at any time.

The first time you start PicPicker, a short introduction shows these steps, and hints below
the picture accompany your first decisions. A hint goes away once you have done what it
describes or chosen "Got it"; "No more hints" switches them all off. "Help" → "Introduction"
shows the introduction again and brings the hints back.

### 1 · Select

Go through all pictures and decide: thumbs up keeps a picture, thumbs down rejects it. Use the
buttons, or `↑` and `↓` on the keyboard. `→` skips a picture without deciding, `←` goes back, and
every decision can be changed later.

### 2 · Refine

Too many pictures kept? Refining shows only the kept ones again, so that you can take out the
weaker ones. Repeat it as often as you like.

**Save selection** then copies the kept pictures into the target folder. If you change your mind
later and save again, PicPicker adds and removes copies to match. It only ever removes copies it
made itself.

### 3 · Assign to albums

Create albums, each with a name and an icon: one per person who should get pictures, or
"Photo book", "Prints", "Calendar". Then go through the kept pictures and put each one into one
or more albums with a click or the number keys. "All" marks a picture that belongs in every
album.

![A kept picture with the albums Nora, Ben and All to choose from](docs/screenshots/assign.jpg)

**Finalize** creates a subfolder for every album in the target folder and copies the pictures
into them. Like saving, it can be repeated after changes.

### Overview

The overview shows where you are in each step, what the next step is, and how many pictures
each album has. A click on an album shows just its pictures.

![The overview with the three steps, the albums and the target folder](docs/screenshots/overview.png)

## Keyboard shortcuts

Everything can be done with the mouse, but the keyboard is faster. Press `?` in the application
for the full list.

| Action | Key |
|---|---|
| Keep (thumbs up) | `↑`, `J` or `Y` |
| Reject (thumbs down) | `↓` or `N` |
| Next picture, without deciding | `→` or Space |
| Previous picture | `←` |
| Refine the selection, on/off | `V` |
| Save selection | `S` |
| Put into an album, or take out again | `1` … `9` |
| Mark for "All" | `0` or `A` |
| Take out of all albums | Backspace |
| Undo the last decision or assignment | `Ctrl + Z` (macOS: `Cmd + Z`) |
| Full screen, on/off | `F` |
| Show the shortcuts | `?` |
| Quit | `Esc` or `Q` |

## Good to know

- **Picture formats:** JPEG, PNG, GIF, WebP, BMP, TIFF and HEIC/HEIF. Videos and RAW files are
  not shown.
- **Subfolders** of the source folders are included.
- **File names** stay as they are. If two kept pictures have the same name, the second copy gets
  a suffix such as `holiday_2.jpg`; nothing is ever overwritten.
- **The project** is the file `picpicker-project.json` in the target folder. It holds all
  decisions and albums, so a target folder can be moved or backed up together with its project.
- **The language** follows your system at the first start and can be changed in the menu
  "Language" at any time.
- **If something goes wrong** that PicPicker did not expect, it says so and notes the details in
  the file `picpicker.log`: in `%AppData%\PicPicker` on Windows, `~/Library/Application
  Support/PicPicker` on macOS and `~/.config/PicPicker` on Linux. Your decisions are saved the
  moment you make them, so nothing is lost. The file is worth attaching when you report a problem.

## License

PicPicker is free and open source, published under the [MIT license](LICENSE). It contains
software of others, listed with its licenses in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Development

How to build, test and package PicPicker, and how the repository is organised, is described in
[DEVELOPMENT.md](DEVELOPMENT.md). The full specification (in German) is in [SPEC.md](SPEC.md).

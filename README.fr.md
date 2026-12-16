# PicPicker

[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Français** · [Italiano](README.it.md) · [Svenska](README.sv.md)

[![CI](https://github.com/winterMate/picpicker/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/winterMate/picpicker/actions/workflows/ci.yml?query=branch%3Amain)
[![Dernière version](https://img.shields.io/github/v/release/winterMate/picpicker?label=release)](https://github.com/winterMate/picpicker/releases/latest)
[![Licence : MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

PicPicker est une application de bureau pour trier rapidement des images. Elle affiche les
images de tes dossiers une par une : le pouce levé garde une image, le pouce baissé la rejette.
Les images gardées sont copiées dans un dossier de ton choix et peuvent ensuite être réparties
dans des albums, dont chacun devient un sous-dossier.

![Une image gardée, avec les étapes au-dessus et, en dessous, le pouce baissé et le pouce levé](docs/screenshots/select.jpg)

- **Tes originaux ne sont jamais modifiés.** PicPicker se contente de les lire et d’en faire des
  copies.
- **Tout reste sur ton ordinateur.** Pas de compte, pas de cloud, pas d’envoi de fichiers.
- **Une touche par image.** Les touches fléchées suffisent pour parcourir des centaines d’images.
- **Arrête-toi quand tu veux.** Chaque décision est enregistrée aussitôt ; reprends plus tard
  là où tu en étais.

PicPicker fonctionne sous Windows, macOS et Linux et parle anglais, allemand, espagnol, français,
italien et suédois.

## Installation

Télécharge le fichier correspondant à ton ordinateur depuis la
[dernière version](https://github.com/winterMate/picpicker/releases/latest). Il n’y a rien
d’autre à installer.

| Système | Fichier | Que faire |
|---|---|---|
| Windows | `PicPicker-…-win-x64-setup.exe` | Lance le programme d’installation. Il ne demande pas de droits d’administrateur et, si tu laisses l’option activée, ajoute « Ouvrir dans PicPicker » au menu contextuel des dossiers. |
| Windows, sans installation | `PicPicker-…-win-x64.zip` | Décompresse-le où tu veux et lance `PicPicker.exe`. |
| macOS, puce Apple (M1 et ultérieures) | `PicPicker-…-osx-arm64.zip` | Décompresse-le et déplace `PicPicker.app` dans « Applications ». |
| macOS, Intel | `PicPicker-…-osx-x64.zip` | Pareil. |
| Linux | `PicPicker-…-linux-x64.tar.gz` | Décompresse-le et lance `PicPicker` dans le dossier `PicPicker`. |

Pour Windows et Linux sur processeurs ARM, prends les fichiers dont le nom contient `arm64`.

PicPicker n’est pas signé avec un certificat de Microsoft ou d’Apple ; les deux systèmes posent
donc une question avant le premier lancement :

- **Windows** affiche « Windows a protégé votre ordinateur ». Choisis « Informations
  complémentaires », puis « Exécuter quand même ».
- **macOS** indique que l’application n’a pas pu être vérifiée. Ouvre Réglages Système, va dans
  « Confidentialité et sécurité », fais défiler vers le bas et choisis « Ouvrir quand
  même » à côté de PicPicker. Ce n’est nécessaire qu’une fois.
- **Linux** a besoin de la bibliothèque `libfontconfig1`, déjà présente sur la plupart des
  systèmes de bureau.

## Comment ça marche

Le travail s’organise en **projets**. Un projet est une liste de dossiers source, où se trouvent
tes images, et un dossier cible, où vont les images que tu gardes. Choisis « Nouveau
projet », ajoute les dossiers, et PicPicker affiche la première image. Tu peux aussi lancer
PicPicker avec un dossier pour simplement le parcourir ; il demande un projet dès que tu
gardes ou rejettes quelque chose.

Au-dessus de l’image se trouvent les trois étapes. Tu peux passer de l’une à l’autre à tout
moment.

Au premier lancement de PicPicker, une courte introduction présente ces étapes, et des astuces
sous l’image accompagnent tes premières décisions. Une astuce disparaît une fois que tu as
fait ce qu’elle décrit ou choisi « Compris » ; « Ne plus afficher d’astuces » les désactive
toutes. « Aide » → « Introduction » affiche de nouveau l’introduction et fait revenir les
astuces.

### 1 · Sélectionner

Parcours toutes les images et décide : le pouce levé garde une image, le pouce baissé la
rejette. Utilise les boutons, ou `↑` et `↓` au clavier. `→` passe une image sans décider, `←`
revient en arrière, et chaque décision peut être modifiée plus tard.

### 2 · Affiner

Trop d’images gardées ? L’affinage ne montre à nouveau que les images gardées, pour que tu
puisses retirer les moins bonnes. Recommence aussi souvent que tu le souhaites.

**Enregistrer la sélection** copie ensuite les images gardées dans le dossier cible. Si tu
changes d’avis plus tard et enregistres de nouveau, PicPicker ajoute et supprime des copies en
conséquence. Il ne supprime jamais que des copies qu’il a faites lui-même.

### 3 · Attribuer aux albums

Crée des albums, chacun avec un nom et une icône : un par personne qui doit recevoir des images,
ou « Livre photo », « Tirages », « Calendrier ». Parcours ensuite les images gardées et place
chacune dans un ou plusieurs albums d’un clic ou avec les touches numériques. « Tous » marque
une image qui a sa place dans chaque album.

![Une image gardée avec, au choix, les albums Nora, Ben et Tous](docs/screenshots/assign.jpg)

**Finaliser** crée dans le dossier cible un sous-dossier pour chaque album et y copie les images.
Comme l’enregistrement, cette opération peut être répétée après des modifications.

### Vue d’ensemble

La vue d’ensemble montre où tu en es dans chaque étape, quelle est l’étape suivante et
combien d’images contient chaque album. Un clic sur un album n’affiche que ses images.

![La vue d’ensemble avec les trois étapes, les albums et le dossier cible](docs/screenshots/overview.png)

## Raccourcis clavier

Tout peut se faire à la souris, mais le clavier est plus rapide. Appuie sur `?` dans
l’application pour obtenir la liste complète.

| Action | Touche |
|---|---|
| Garder (pouce levé) | `↑`, `J` ou `Y` |
| Rejeter (pouce baissé) | `↓` ou `N` |
| Image suivante, sans décider | `→` ou Espace |
| Image précédente | `←` |
| Affiner la sélection, activer/désactiver | `V` |
| Enregistrer la sélection | `S` |
| Placer dans un album, ou en retirer | `1` … `9` |
| Marquer pour « Tous » | `0` ou `A` |
| Retirer de tous les albums | Retour arrière |
| Annuler la dernière décision ou attribution | `Ctrl + Z` (macOS : `Cmd + Z`) |
| Plein écran, activer/désactiver | `F` |
| Afficher les raccourcis | `?` |
| Quitter | `Esc` ou `Q` |

## Bon à savoir

- **Formats d’image :** JPEG, PNG, GIF, WebP, BMP, TIFF et HEIC/HEIF. Les vidéos et les fichiers
  RAW ne sont pas affichés.
- **Les sous-dossiers** des dossiers source sont pris en compte.
- **Les noms de fichier** restent tels quels. Si deux images gardées portent le même nom, la
  seconde copie reçoit un suffixe, par exemple `holiday_2.jpg` ; rien n’est jamais écrasé.
- **Le projet** est le fichier `picpicker-project.json` du dossier cible. Il contient toutes les
  décisions et tous les albums ; un dossier cible peut donc être déplacé ou sauvegardé avec son
  projet.
- **La langue** suit celle de ton système au premier lancement et peut être changée à tout
  moment dans le menu « Langue ».
- **Si un problème survient** auquel PicPicker ne s’attendait pas, il le signale et consigne les
  détails dans le fichier `picpicker.log` : dans `%AppData%\PicPicker` sous Windows, dans
  `~/Library/Application Support/PicPicker` sous macOS et dans `~/.config/PicPicker` sous Linux.
  Tes décisions sont enregistrées au moment où tu les prends ; rien n’est donc perdu. Pense à
  joindre ce fichier lorsque tu signales un problème.

## Licence

PicPicker est un logiciel libre et open source, publié sous la [licence MIT](LICENSE). Il
contient des logiciels de tiers, répertoriés avec leurs licences dans
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) (en anglais).

## Développement

La compilation, les tests et la création des paquets de PicPicker, ainsi que l’organisation du
dépôt, sont décrits dans [DEVELOPMENT.md](DEVELOPMENT.md) (en anglais). La spécification complète
(en allemand) se trouve dans [SPEC.md](SPEC.md).

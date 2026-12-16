# PicPicker

[English](README.md) · [Deutsch](README.de.md) · **Español** · [Français](README.fr.md) · [Italiano](README.it.md) · [Svenska](README.sv.md)

[![CI](https://github.com/winterMate/picpicker/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/winterMate/picpicker/actions/workflows/ci.yml?query=branch%3Amain)
[![Última versión](https://img.shields.io/github/v/release/winterMate/picpicker?label=release)](https://github.com/winterMate/picpicker/releases/latest)
[![Licencia: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

PicPicker es una aplicación de escritorio para hacer una selección de imágenes con rapidez.
Muestra las imágenes de tus carpetas una a una: el pulgar arriba conserva una imagen, el pulgar
abajo la descarta. Las imágenes conservadas se copian en la carpeta que elijas y después se
pueden repartir en álbumes, cada uno de los cuales se convierte en una subcarpeta.

![Una imagen conservada, con los pasos encima y el pulgar abajo y el pulgar arriba debajo](docs/screenshots/select.jpg)

- **Tus originales nunca se modifican.** PicPicker solo los lee y hace copias.
- **Todo se queda en tu ordenador.** No hay cuenta, ni nube, ni subida de archivos.
- **Una tecla por imagen.** Las teclas de flecha bastan para repasar cientos de imágenes.
- **Para cuando quieras.** Cada decisión se guarda al instante; continúa más tarde donde lo dejaste.

Funciona en Windows, macOS y Linux y habla inglés, alemán, español, francés, italiano y sueco.

## Instalación

Descarga el archivo para tu ordenador desde la
[última versión](https://github.com/winterMate/picpicker/releases/latest). No hace falta instalar
nada más.

| Sistema | Archivo | Qué hacer |
|---|---|---|
| Windows | `PicPicker-…-win-x64-setup.exe` | Ejecuta el instalador. No necesita derechos de administrador y, si dejas la opción activada, añade «Abrir en PicPicker» al menú contextual de las carpetas. |
| Windows, sin instalar | `PicPicker-…-win-x64.zip` | Descomprímelo donde quieras e inicia `PicPicker.exe`. |
| macOS, Apple Silicon (M1 y posteriores) | `PicPicker-…-osx-arm64.zip` | Descomprímelo y mueve `PicPicker.app` a «Aplicaciones». |
| macOS, Intel | `PicPicker-…-osx-x64.zip` | Lo mismo. |
| Linux | `PicPicker-…-linux-x64.tar.gz` | Descomprímelo e inicia `PicPicker` en la carpeta `PicPicker`. |

Para Windows y Linux con procesadores ARM, usa los archivos que llevan `arm64` en el nombre.

PicPicker no está firmado con un certificado de Microsoft ni de Apple, por lo que ambos sistemas
preguntan antes del primer inicio:

- **Windows** muestra «Windows protegió su PC». Elige «Más información» y después «Ejecutar de
  todas formas».
- **macOS** indica que no se pudo verificar la aplicación. Abre Ajustes del Sistema, ve a
  «Privacidad y seguridad», desplázate hacia abajo y elige «Abrir igualmente» junto a PicPicker.
  Solo hace falta una vez.
- **Linux** necesita la biblioteca `libfontconfig1`, que la mayoría de los sistemas de escritorio
  ya tienen.

## Cómo funciona

El trabajo se organiza en **proyectos**. Un proyecto es una lista de carpetas de origen, donde
están tus imágenes, y una carpeta de destino, adonde van las imágenes que conservas. Elige «Nuevo
proyecto», añade las carpetas y PicPicker mostrará la primera imagen. También puedes iniciar
PicPicker con una carpeta solo para echarle un vistazo; te pedirá un proyecto en cuanto conserves
o descartes algo.

Encima de la imagen están los tres pasos. Puedes cambiar de uno a otro en cualquier momento.

La primera vez que inicias PicPicker, una breve introducción muestra estos pasos, y unos consejos
debajo de la imagen acompañan tus primeras decisiones. Un consejo desaparece cuando has hecho lo
que describe o has elegido «Entendido»; «No mostrar más consejos» los desactiva todos. «Ayuda» →
«Introducción» muestra de nuevo la introducción y hace volver los consejos.

### 1 · Seleccionar

Repasa todas las imágenes y decide: el pulgar arriba conserva una imagen, el pulgar abajo la
descarta. Usa los botones o `↑` y `↓` en el teclado. `→` omite una imagen sin decidir, `←` vuelve
atrás, y cada decisión se puede cambiar más tarde.

### 2 · Refinar

¿Has conservado demasiadas imágenes? Al refinar solo se muestran de nuevo las conservadas, para
que puedas retirar las más flojas. Repítelo tantas veces como quieras.

**Guardar selección** copia después las imágenes conservadas en la carpeta de destino. Si más
tarde cambias de opinión y vuelves a guardar, PicPicker añade y elimina copias para que todo
coincida. Solo elimina copias que hizo él mismo.

### 3 · Asignar a álbumes

Crea álbumes, cada uno con un nombre y un icono: uno por cada persona que deba recibir imágenes,
o «Álbum de fotos», «Copias en papel», «Calendario». Después repasa las imágenes conservadas y
pon cada una en uno o varios álbumes con un clic o con las teclas numéricas. «Todos» marca una
imagen que debe ir en todos los álbumes.

![Una imagen conservada con los álbumes Nora, Ben y Todos para elegir](docs/screenshots/assign.jpg)

**Finalizar** crea en la carpeta de destino una subcarpeta para cada álbum y copia en ellas las
imágenes. Igual que el guardado, se puede repetir después de hacer cambios.

### Resumen

El resumen muestra por dónde vas en cada paso, cuál es el paso siguiente y cuántas imágenes tiene
cada álbum. Un clic en un álbum muestra solo sus imágenes.

![El resumen con los tres pasos, los álbumes y la carpeta de destino](docs/screenshots/overview.png)

## Atajos de teclado

Todo se puede hacer con el ratón, pero el teclado es más rápido. Pulsa `?` en la aplicación para
ver la lista completa.

| Acción | Tecla |
|---|---|
| Conservar (pulgar arriba) | `↑`, `J` o `Y` |
| Descartar (pulgar abajo) | `↓` o `N` |
| Imagen siguiente, sin decidir | `→` o Espacio |
| Imagen anterior | `←` |
| Refinar la selección, activar/desactivar | `V` |
| Guardar selección | `S` |
| Poner en un álbum o volver a quitar | `1` … `9` |
| Marcar para «Todos» | `0` o `A` |
| Quitar de todos los álbumes | Retroceso |
| Deshacer la última decisión o asignación | `Ctrl + Z` (macOS: `Cmd + Z`) |
| Pantalla completa, activar/desactivar | `F` |
| Mostrar los atajos | `?` |
| Salir | `Esc` o `Q` |

## Conviene saber

- **Formatos de imagen:** JPEG, PNG, GIF, WebP, BMP, TIFF y HEIC/HEIF. Los vídeos y los archivos
  RAW no se muestran.
- **Las subcarpetas** de las carpetas de origen se incluyen.
- **Los nombres de archivo** se quedan como están. Si dos imágenes conservadas tienen el mismo
  nombre, la segunda copia recibe un sufijo, como `holiday_2.jpg`; nunca se sobrescribe nada.
- **El proyecto** es el archivo `picpicker-project.json` de la carpeta de destino. Contiene todas
  las decisiones y los álbumes, de modo que una carpeta de destino se puede mover o copiar como
  respaldo junto con su proyecto.
- **El idioma** sigue al del sistema en el primer inicio y se puede cambiar en cualquier momento
  en el menú «Idioma».
- **Si algo sale mal** y PicPicker no lo esperaba, lo dice y anota los detalles en el archivo
  `picpicker.log`: en `%AppData%\PicPicker` en Windows, en `~/Library/Application
  Support/PicPicker` en macOS y en `~/.config/PicPicker` en Linux. Tus decisiones se guardan en
  el momento en que las tomas, así que no se pierde nada. Vale la pena adjuntar el archivo cuando
  informes de un problema.

## Licencia

PicPicker es libre y de código abierto, publicado bajo la [licencia MIT](LICENSE). Contiene
software de terceros, que figura con sus licencias en
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) (en inglés).

## Desarrollo

Cómo compilar, probar y empaquetar PicPicker, y cómo está organizado el repositorio, se describe
en [DEVELOPMENT.md](DEVELOPMENT.md) (en inglés). La especificación completa (en alemán) está en
[SPEC.md](SPEC.md).

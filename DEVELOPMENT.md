# Developing PicPicker

This file is for those who build or change PicPicker. What the application does and how to
install it is described in [README.md](README.md); the full specification (in German) is in
[SPEC.md](SPEC.md).

The README exists once for every language the application speaks: `README.md` in English is the
original, and `README.<language>.md` (`README.de.md`, `README.es.md`, `README.fr.md`,
`README.it.md`, `README.sv.md`) are its translations. They are maintained together:

- A change to `README.md` is made in every translation as part of the same change.
- What the application shows (menus, buttons, steps, keys) is written exactly as in
  `src/PicPicker.App/Localization/Strings.<language>.resx`, and "Open in PicPicker" as in
  `packaging/windows/installer.nsi`. When such a text changes, the READMEs change with it.
- Every variant starts with the same line of links to the others, with its own language in bold.
- The translations address the reader informally, as the application does; see "Adding a
  language".
- A new language of the application gets a `README.<language>.md` and an entry in that line in
  every variant.
- Links, pictures, commands and file names are the same in every variant. The pictures show the
  English interface.

## Build, test, run

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download). On Linux, rendering
additionally needs `libfontconfig1`.

```sh
dotnet build                         # build everything; warnings are errors
dotnet test                          # run all tests
dotnet format --verify-no-changes    # check the code style
dotnet run --project src/PicPicker.App
```

Without the SDK, `scripts/dotnet.sh` runs the same commands inside the container the packages
are built in (see [Packages](#packages)); only Podman or Docker is needed then:

```sh
scripts/dotnet.sh build
scripts/dotnet.sh test --filter-class "*FinalizeTests"
```

A project file or a target folder can be passed as an argument to open it right away:

```sh
dotnet run --project src/PicPicker.App -- /path/to/target-folder
```

Any other folder or file as an argument opens a preview: the pictures of that folder (for a file:
of the folder it lies in) are shown at once, and a project is only asked for when you start to
keep, reject or assign pictures.

```sh
dotnet run --project src/PicPicker.App -- /path/to/pictures
```

### Checks

What can be checked by a machine is, and a failed check fails the build:

| Check | What it enforces | Where it is set |
|---|---|---|
| Compiler and .NET analyzers | Nullable reference types and every rule of the .NET analyzers (`AnalysisLevel` `latest-all`); warnings are errors. | `Directory.Build.props`; rules that do not fit are switched off in `.editorconfig`, each with its reason. |
| Code style | The conventions for naming and formatting, at build time and with `dotnet format`. | `.editorconfig` |
| Threading analyzers | No `async void`, no blocking wait on a task, no task whose failure nobody would see. | `Microsoft.VisualStudio.Threading.Analyzers`; the rules chosen are in `.editorconfig`. |
| Forbidden APIs | The current time comes from a `TimeProvider`, never from `DateTime.Now`; a few more. | `src/BannedSymbols.txt`: one line per API with what to use instead. |
| Architecture tests | The direction of the dependencies: Core knows no user interface, the parts of Core build on each other in one direction, view models know no views, files are only touched through `IFileSystem`, classes are sealed. | `tests/PicPicker.Tests/Architecture`, written with [ArchUnitNET](https://github.com/TNG/ArchUnitNET). |
| Locked packages | Every package, transitive ones included, has exactly the version recorded. | `packages.lock.json` next to each project |
| Vulnerable packages | A package with a known vulnerability fails the restore. | `NuGetAudit` in `Directory.Build.props` |
| Coverage | The tests execute at least a set share of the lines. | `scripts/coverage.sh` |
| Credentials | No password, token or private key gets into a commit. | `scripts/secrets.sh`, which runs [gitleaks](https://github.com/gitleaks/gitleaks) |

```sh
scripts/check.sh           # build, formatting and architecture tests: what the pre-commit hook runs
scripts/check.sh all       # the same and all other tests
scripts/coverage.sh        # all tests with coverage; the report is TestResults/coverage.cobertura.xml
scripts/secrets.sh         # credentials in the files to be committed: what the pre-commit hook runs
scripts/secrets.sh history # the same in every commit of this clone
```

The first three use `scripts/dotnet.sh`, so they work with or without the SDK. To have
`scripts/check.sh` run before every commit that contains code, together with the check of the
[version](#version) and the search for credentials, enable the hook once per clone:

```sh
git config core.hooksPath .githooks
```

The hook checks the files as they are in the working folder and takes about as long as an
incremental build; `git commit --no-verify` skips it.

The search for credentials is part of every commit, also one without code. It runs gitleaks
from its public container image, pinned to a version in `scripts/secrets.sh`, so it needs Podman
or Docker and, the first time, a download of the image; without a container engine the commit
is refused. It looks at the files as they are staged. If it finds something, nothing is
committed and it names the file and the line. A line that only looks like a credential, such
as a made-up token in a test, is let through with the comment `gitleaks:allow` in that line.

The same setting enables a second hook, `.githooks/commit-msg`. It refuses a commit message
with the marks a coding agent adds about itself: a `Co-Authored-By` line naming Claude or
Anthropic, a `Claude-Session` line, a link to a Claude session, or "Generated with Claude
Code". A session link leads to a private conversation and has no place in a public history.
Co-authors who are people are not affected.

When a rule is in the way, the order of preference is: change the code; switch the rule off in
`.editorconfig` with the reason, if it does not fit the project at all; suppress it at the one
place with `[SuppressMessage]` and a justification, if it is right in general but wrong there.
An architecture rule is changed in the test, together with the documentation that states it.

After adding, removing or updating a package, a normal restore (`scripts/dotnet.sh restore`)
updates the `packages.lock.json` files; commit them with the change. Dependabot
(`.github/dependabot.yml`) proposes updates of packages and of the GitHub Actions, which are
pinned to commits in `.github/workflows/ci.yml`.

### Unexpected failures

Expected failures are results, not exceptions (see the layout of `PicPicker.Core` below). For
everything else there is one path, so that nothing fails without a trace:

- `Program` logs what nobody handles: exceptions that end the application, tasks whose failure
  nobody looked at, and the warnings of Avalonia.
- A failure on the UI thread, and the failure of work that runs on without being awaited
  (`task.Forget(shell.ReportUnexpected)` instead of `_ = task`), reaches
  `IShell.ReportUnexpected`: it is logged and shown to the user, and the application goes on.
- The log is `picpicker.log` next to the settings file (`FileErrorLog`); a full log becomes
  `picpicker.log.1`.

### Packages

```sh
scripts/build-all.sh           # all platforms; or name some: scripts/build-all.sh win-x64 osx-arm64
```

This builds the packages for all target platforms – `win-x64`, `win-arm64`, `osx-arm64`,
`osx-x64`, `linux-x64`, `linux-arm64` – inside a container, so only [Podman](https://podman.io)
or Docker is needed, not the .NET SDK. The container is described in
`scripts/container/Containerfile`. The results lie in `publish/`:

| File | Content |
|---|---|
| `<platform>/` | The package itself. |
| `PicPicker-<version>-win-*-setup.exe`, `PicPicker-<version>-win-*.zip` | Windows: installer, and the package as an archive. |
| `PicPicker-<version>-osx-*.zip` | macOS: `PicPicker.app` as an archive. |
| `PicPicker-<version>-linux-*.tar.gz` | Linux: the package as an archive. |

CI builds the same packages for every push and pull request and keeps the archives and
installers as the artifact `packages` of the run.

With the .NET SDK installed, a single package can also be built without a container:

```sh
scripts/publish.sh osx-arm64   # or osx-x64, win-x64, win-arm64, linux-x64, linux-arm64
```

The result in `publish/<platform>` contains the .NET runtime; nothing needs to be installed on
the machine it runs on. Packages for every platform can be built on any platform. The packages
are not signed.

### Version

The version of the application is set in one place, `<Version>` in `Directory.Build.props`. The
application shows it on the start page and in the Help menu; the macOS bundle and the Windows
installer take it from there too.

The version follows [Semantic Versioning 2.0.0](https://semver.org): `MAJOR.MINOR.PATCH`,
optionally followed by a pre-release such as `-beta.1`. Every change to the application raises
it, in the same commit as the change:

| Part | Raised when | Examples |
|---|---|---|
| MAJOR | Something users rely on stops working as before. | A feature or a supported platform is removed; project files written by the previous version can no longer be opened; a keyboard shortcut or the way pictures are copied changes incompatibly. |
| MINOR | Something is added, and everything that worked before still does. | A new feature, option, language, or supported picture format; a new format version of the project file that older files are upgraded to. |
| PATCH | Behaviour is corrected or kept, nothing is added. | A bug fix, a faster or tidier implementation, corrected texts, updated dependencies, changes to icon or packaging. |

If a change fits several rows, the highest one counts. Changes that do not reach the user –
tests, documentation, scripts, CI – leave the version as it is.

```sh
scripts/version.sh bump patch    # or minor, major
scripts/version.sh set 2.0.0-beta.1
```

`scripts/version.sh check` refuses changes to `src/`, `schema/`, `packaging/` or
`Directory.Packages.props` that come without a higher version. CI runs it for every push and
pull request, and the pre-commit hook (see [Checks](#checks)) before every commit.

### Releases

A release is a tag `v<version>` on `main`, for example `v1.0.0`, and a release on GitHub made
from it:

```sh
git tag -a v1.0.0 -m "PicPicker 1.0.0" && git push origin v1.0.0
gh release create v1.0.0 --verify-tag --title "PicPicker 1.0.0" --notes "…"
```

Publishing the release, with `gh` or on the website, makes CI build the packages from the tag
and attach the archives and installers to the release; this takes a few minutes. The run fails
if the tag does not name the version in `Directory.Build.props`. To attach the packages to a
release that already exists, or to attach them again, start the workflow by hand:

```sh
gh workflow run CI -f release_tag=v1.0.0
```

### Icon

The icon is drawn in `packaging/icon/picpicker.svg`. The files made from it,
`packaging/macos/PicPicker.icns` and `src/PicPicker.App/Assets/picpicker.ico`, are checked in.
After changing the drawing, build them again (on macOS):

```sh
scripts/make-icons.sh
```

### Installer for Windows

```sh
scripts/installer-windows.sh win-x64   # or win-arm64
```

This packs `publish/<platform>` (building it first if it is missing) into
`publish/PicPicker-<version>-<platform>-setup.exe`. It requires [NSIS](https://nsis.sourceforge.io)
(`makensis`), which runs on Windows, macOS and Linux.

The installer needs no administrator rights: it installs for the current user into
`%LOCALAPPDATA%\Programs\PicPicker`, adds PicPicker to the Start menu and to the list of installed
apps, from where it can be uninstalled, and, unless deselected, adds "Open in PicPicker" to the
context menu of folders in the Explorer. It is in English, German, Spanish, French, Italian or
Swedish, following the language of Windows, and like the packages it is not signed.

### Installing on macOS

```sh
scripts/install-macos.sh
```

This copies `PicPicker.app` from `publish/<platform>` into `/Applications` (building it first if
it is missing) and installs the Finder quick action "Open in PicPicker". After that, a right
click on a folder in the Finder offers "Open in PicPicker" under "Quick Actions"; it starts
PicPicker with that folder as its argument. Which quick actions the menu shows can be changed
in System Settings under "Login Items & Extensions" → "Finder".

### Screenshots of the views

The test `ViewRenderingTests` walks through the application without a screen. With the
environment variable `PICPICKER_SCREENSHOTS` set to a folder, it saves a picture of every step:

```sh
PICPICKER_SCREENSHOTS=artifacts/screenshots dotnet test
```

The pictures in `docs/screenshots`, which `README.md` and its translations show, are made this
way: `select.jpg` from `05-review-kept.png`, `assign.jpg` from `10-assign.png` and
`overview.png` from `11-assign-summary.png`. On Linux the album icons need a font with coloured emoji, for example
`fonts-noto-color-emoji`. Make them again when the look of these views changes.

## Layout of the repository

| Path | Content |
|---|---|
| `src/PicPicker.Core` | Everything that is not user interface: project model, project file, scanning, copying. Knows neither Avalonia nor any user-visible text. |
| `src/PicPicker.App` | The user interface, built with Avalonia following MVVM. |
| `tests/PicPicker.Tests` | Tests for both; `Core/` covers the acceptance criteria of the specification, `App/` the view models and views, `Architecture/` the rules of the architecture. |
| `src/BannedSymbols.txt` | The APIs the code must not use, each with what to use instead. |
| `packages.lock.json` (next to each project) | The exact versions of all packages; updated by a restore, checked by CI. |
| `nuget.config` | Packages come from nuget.org only. |
| `schema/picpicker-project.schema.json` | JSON schema of the project file; the reference for its format. |
| `schema/picpicker-project.v1.schema.json` | Schema of format version 1, kept because such files are still read and upgraded. |
| `scripts/dotnet.sh` | Runs `dotnet` with the installed SDK or, without one, inside the container. |
| `scripts/check.sh` | Build, formatting and architecture tests: what the pre-commit hook runs. |
| `scripts/coverage.sh` | Runs all tests and fails if they cover too little. |
| `scripts/secrets.sh` | Searches the files to be committed, or the history, for credentials. |
| `scripts/publish.sh` | Builds a self-contained package for one platform. |
| `scripts/install-macos.sh` | Installs the application and the Finder quick action on this Mac. |
| `scripts/installer-windows.sh` | Builds the installer for Windows from a package. |
| `packaging/windows` | `installer.nsi`, the definition of the installer for Windows. |
| `packaging/macos` | `Info.plist` of the application bundle and the Finder quick action "Open in PicPicker". |
| `README.md`, `README.<language>.md` | The guide for users, in English and in every other language of the application. |
| `docs/screenshots` | The pictures shown in `README.md` and its translations. |

Inside `PicPicker.Core`:

| Folder | Responsibility |
|---|---|
| `Model` | State of a project. `Project` is the only place where it changes, through named operations. |
| `Persistence` | Reading and writing `picpicker-project.json`, validation against the schema, automatic saving. |
| `Scanning` | Finding the pictures in the source folders. |
| `Copying` | Reconciling the target folder with the project: shared by "save selection" and "finalize". |
| `Recipients` | Rules for the names of albums and the icons to choose from. |
| `Projects` | Creating and opening projects; `OpenProject` ties the parts together. |
| `IO` | The narrow file system interface that makes failures testable. |

Inside `PicPicker.App`:

| Folder | Responsibility |
|---|---|
| `ViewModels` | All behavior of the user interface, testable without a screen. The two large ones delegate: `MainWindowViewModel` to `ShellOverlays` (dialogs, progress, failures), `ReviewViewModel` to `ImageDisplay`, `CopyWorkflow` and `ReviewTally`. |
| `Views` | XAML views without logic. `MainWindow` forwards keys and window events to its view model. |
| `Localization` | Texts in `Strings.resx` (English) and `Strings.<language>.resx`, and access to them. |
| `Input` | The keyboard shortcuts. |
| `Imaging` | Decoding pictures for display. |
| `Services` | Folder dialogs, file manager, settings, picture cache, error log. |

## Adding a language

Copy `src/PicPicker.App/Localization/Strings.resx` to `Strings.<language code>.resx` (for
example `Strings.pt.resx`) and translate the values. Set `PluralRule` to the rule that fits the
language (see `PluralRules.cs`) and add further plural forms (`_few`, `_many`) where the language
needs them. The language then appears in the "Language" menu; no code needs to change. The
tests in `LocalizationTests` check that keys and placeholders match the English texts.

The translations address the user informally, in the application, the installer and the
READMEs alike: "du" in German, "tú" in Spanish, "tu" in French and Italian, "du" in Swedish,
never "Sie", "usted", "vous" or "Lei". A new language uses the form that reads the same way.
Texts that address nobody (labels, messages, instructions in the infinitive) stay as they are.
The names of things the operating system shows, such as "Windows protegió su PC", are quoted
as the system writes them. Add a `README.<language code>.md` as well; see the top of this file.

## Third-party libraries

| Library | Purpose | License |
|---|---|---|
| [Avalonia](https://avaloniaui.net) | User interface on all three platforms | MIT |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | Observable properties and commands for view models | MIT |
| [Magick.NET](https://github.com/dlemstra/Magick.NET) | Decoding HEIC/HEIF and TIFF for display | Apache 2.0 |
| [JsonSchema.Net](https://github.com/json-everything/json-everything) | Validating the project file against its schema | MIT (version 8.0.5, see below) |
| [xunit.v3](https://xunit.net) | Tests | Apache 2.0 |
| [ArchUnitNET](https://github.com/TNG/ArchUnitNET) | Tests of the architecture rules | Apache 2.0 |
| [Microsoft.Testing.Extensions.CodeCoverage](https://www.nuget.org/packages/Microsoft.Testing.Extensions.CodeCoverage) | Measuring the coverage of the tests | Microsoft .NET Library License (not open source; free to use for developing and testing) |
| [Microsoft.VisualStudio.Threading.Analyzers](https://github.com/microsoft/vs-threading) | Analyzer for `async`/`await` mistakes | MIT |
| [Microsoft.CodeAnalysis.BannedApiAnalyzers](https://github.com/dotnet/roslyn) | Analyzer for the APIs in `src/BannedSymbols.txt` | MIT |

JsonSchema.Net is pinned to 8.0.5 on purpose. From version 9.0 on, its binary packages come with
an additional maintenance-fee agreement that has to be accepted; 8.0.5 is the last release under
the plain MIT license.

Magick.NET is pinned to 14.17.2 for a similar reason: from 15.0 on the package no longer
contains the native library for Intel Macs.

The thumb icons are from [Material Design Icons](https://pictogrammers.com/library/mdi/)
(Apache 2.0).

The last four and xunit take part in building and testing only; nothing of them is in the
packages.

These are the libraries referenced directly; `THIRD-PARTY-NOTICES.md` also covers what they
bring along, such as Skia, the font Inter and the image libraries inside Magick.NET.

### Licenses in the packages

Every package carries `LICENSE` and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) in its
folder `licenses`, together with the license and notice files that the NuGet packages and the
.NET runtime inside it come with; `PicPicker.App.csproj` collects those when publishing. A new
dependency therefore needs an entry in `THIRD-PARTY-NOTICES.md`, and nothing else.

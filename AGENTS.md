# AGENTS.md

This file provides guidance to coding agents when working with code in this repository.

PicPicker is a cross-platform desktop application (Windows, macOS, Linux) for sorting out
pictures, written in C# on .NET 10 with Avalonia. `README.md` is the guide for users,
translated as `README.<language>.md` into every language of the application;
`DEVELOPMENT.md` describes building, packaging and the layout of the repository; `SPEC.md` (in
German) is the specification, with numbered requirements (`F1`, `F4a`, …) and acceptance
criteria that the tests in `tests/.../Core` cover.

## Commands

```sh
dotnet build                         # warnings are errors, code style included
dotnet test                          # all tests
dotnet format --verify-no-changes    # style check; CI fails on it
dotnet run --project src/PicPicker.App [-- /path/to/folder-or-project-file]
scripts/check.sh                     # restore (locked), build, format, architecture tests: the pre-commit hook
scripts/coverage.sh                  # all tests with coverage; fails below the share CI requires
scripts/secrets.sh                   # credentials in the staged files (gitleaks): the pre-commit hook
```

Without a .NET SDK on the machine, `scripts/dotnet.sh <arguments>` runs `dotnet` inside the
build container (Podman or Docker); `scripts/check.sh` and `scripts/coverage.sh` use it.

The tests use xunit.v3 on Microsoft.Testing.Platform (`global.json`), so the VSTest option
`--filter` does not apply. Select tests with the xunit options instead; `*` is a wildcard:

```sh
dotnet test --filter-class "*FinalizeTests"
dotnet test --filter-method "*Some_part_of_the_test_name*"
```

`PICPICKER_SCREENSHOTS=artifacts/screenshots dotnet test` makes `ViewRenderingTests` save a
picture of every step of the application: the way to look at a change to a view without a screen.

Packages are built with `scripts/build-all.sh [platform…]` inside a container (Podman or
Docker, no .NET SDK needed) or, with the SDK, `scripts/publish.sh <platform>`.

## Checks

The build runs every .NET analyzer rule (`AnalysisLevel` `latest-all`), the threading analyzers
and the forbidden APIs in `src/BannedSymbols.txt`; rules that do not fit are switched off in
`.editorconfig` with their reason. Do not add `#pragma warning disable`; where a rule is right
in general but wrong at one place, use `[SuppressMessage]` with a justification.
`tests/.../Architecture/ArchitectureTests.cs` (ArchUnitNET) checks the dependency rules below
against the compiled assemblies; if a change breaks one, change the code, not the rule, unless
the architecture itself is meant to change.

Packages are locked: after changing `Directory.Packages.props`, run a restore and include the
updated `packages.lock.json` files. CI restores with `--locked-mode`.

## Version

The version of the application follows Semantic Versioning and is set in `<Version>` in
`Directory.Build.props`. Whenever you change anything under `src/`, `schema/`, `packaging/` or
`Directory.Packages.props`, raise the version as part of the same change, without being asked:

```sh
scripts/version.sh bump patch   # bug fix, refactoring, texts, dependencies, icon, packaging
scripts/version.sh bump minor   # something new; everything that worked before still does
scripts/version.sh bump major   # something users rely on stops working as before
```

DEVELOPMENT.md, section "Version", has the full rules. If a change fits several, the highest counts.
Raise once per commit, not once per edit: if the version is already higher than in `HEAD`
(`git show HEAD:Directory.Build.props`), raise it further only when the new change needs a
higher part than the pending one (pending patch, new feature: go to the next minor instead).
Changes to tests, documentation, scripts or CI alone do not raise it. Say in your summary which
part you raised and why.

`scripts/version.sh check` enforces this in CI and, where enabled, in the pre-commit hook
(`.githooks/`).

## Architecture

Two projects, with a strict direction: `PicPicker.App` depends on `PicPicker.Core`, never the
other way round.

**`PicPicker.Core`** knows neither Avalonia nor any user-visible text. Expected failures are
returned as `Result<TValue, TError>` or error objects with a kind, not thrown and not as
messages; the App turns them into text (`ViewModels/ErrorTexts.cs`).

- `Model/Project` is the only place where the state of a project changes, through named
  operations (`SetDecision`, `ToggleAssignment`, …). The state itself is the immutable
  `ProjectSnapshot`; every operation replaces it and raises `Changed`.
- `Projects/OpenProject` ties the parts together: it holds the `Project`, the `ImageCatalog`
  from the last scan and the operations on the target folder. It subscribes to `Changed` and
  hands every snapshot to `ProjectAutoSaver`, which writes in the background and only ever the
  newest state. Nothing else saves. A preview is an `OpenProject` without target folder and
  auto-saver (`IsPreview`).
- `Copying` serves both "save selection" and "finalize" with one mechanism: `CopyPlanner`
  compares the project with the target folder and returns steps, a `CopyLayout`
  (`SelectionLayout`, `RecipientFolderLayout`) says where copies belong. Source files are only
  ever copied, never changed.
- All file access goes through `IO/IFileSystem`, in the App as well, so that tests can make it
  fail (`tests/.../Support/FailingCopyFileSystem.cs`). Time comes from a `TimeProvider`.
- Every `await` in Core says where it continues (CA2007): `ConfigureAwait(true)` where the
  project is touched afterwards, because it is only ever changed from the caller's thread,
  otherwise `ConfigureAwait(false)`. App and tests do not use `ConfigureAwait`.
- JSON is read and written through source-generated contexts only (`ProjectJsonContext`, in the
  App `AppSettingsJsonContext`); reflection-based serialization is switched off.

**The project file** (`picpicker-project.json` in the target folder) is the single source of
truth for a project. `schema/picpicker-project.schema.json` is the reference for its format; it
is embedded into Core and shipped next to the application, and a test checks that every property
in it has a title and a description. A change to the format means: a new
`ProjectFileFormat.Version`, the previous schema kept as `picpicker-project.v<n>.schema.json`,
and an upgrade step in `ProjectFileUpgrade`, because older files are still read.

**`PicPicker.App`** follows MVVM with CommunityToolkit.Mvvm source generators
(`[ObservableProperty]` on partial properties, `[RelayCommand]`) and compiled bindings.

- `MainWindowViewModel` is the shell: it owns `CurrentPage` (start, project setup, review,
  recipients), switches between the pages and implements `IShell`, through which pages ask
  questions (`AskAsync`, `ConfirmAsync`), show messages and show progress. Dialogs and the busy
  display are view models rendered inside the main window, not separate windows; `ShellOverlays`
  holds them and is the `IShell` the pages get.
- The types of the App are `internal` (the tests see them through `InternalsVisibleTo`); views
  carry `x:ClassModifier="internal"`.
- Nothing fails without a trace. There is no `async void`; work that is not awaited is started
  with `task.Forget(shell.ReportUnexpected)`, never `_ = task`. `IShell.ReportUnexpected` writes
  to the error log (`Services/FileErrorLog`, `picpicker.log` next to the settings) and tells
  the user; `Program` logs whatever is not handled at all.
- Views contain no logic. All behavior is in the view models, which reach the outside world only
  through interfaces in `Services` (`IFolderPicker`, `IFileManager`, `IImageLoader`,
  `IErrorLog`) and Core's `IFileSystem`, bundled for the shell as `AppServices`; the tests
  replace them with the fakes in `tests/.../Support`.
- Every text the user sees comes from `Localization/Strings.resx` (English, the base) and
  `Strings.<language>.resx`, in XAML through the `{l:T Key}` markup extension, in view models through
  `Localizer`. A new text needs an entry in every `.resx`; `LocalizationTests` checks that
  keys and placeholders match. Plurals use key suffixes selected by `PluralRules`. Translations
  address the user informally (German "du", Spanish "tú", French and Italian "tu", Swedish
  "du"), in the application, the installer and the READMEs.
- Keyboard shortcuts are defined in one place, `Input/ShortcutMap`; the help overlay
  (`ShortcutHelp`) is built from it. On macOS the menus go into the system menu bar (`Views/MacMenuBar`).

## Conventions

- Test names are sentences with underscores (`The_examples_inside_the_schema_are_valid`).
  View-model and view tests run against headless Avalonia (`Support/HeadlessApp`,
  `Support/WindowHarness`).
- Package versions are managed centrally in `Directory.Packages.props`. JsonSchema.Net (8.0.5)
  and Magick.NET (14.17.2) are pinned on purpose, for a license and for Intel Macs; the comments
  there say why. Do not raise them.
- Code, comments and documentation are in English; only `SPEC.md`, the translated texts
  (`Strings.<language>.resx`) and the translations of the README (`README.<language>.md`) are
  not. A change to `README.md` goes into every translation in the same change; DEVELOPMENT.md
  has the rules.
- Text files are checked out with LF on every system (`.gitattributes`).
- Commit messages carry no attribution or session lines of a coding agent: no `Co-Authored-By`
  naming Claude or Anthropic, no `Claude-Session`, no link to a session, no "Generated with
  Claude Code". The hook `.githooks/commit-msg` refuses them.

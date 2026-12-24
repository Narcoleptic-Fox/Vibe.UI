# Vibe.UI CLI: how it works

*Last checked against the source 2026-12-23.*

`Vibe.UI.CLI` is a .NET 10 global tool (`vibe`) that copies Vibe.UI component source into a
Blazor project. The project then owns the copied Razor, CSS, C# and JavaScript; it needs no
`Vibe.UI` package reference.

This page is for people changing the tool or wanting to know what it does to a project. The
commands, their options and what each one writes are in the
[CLI readme](../src/Vibe.UI.CLI/README.cli.md), which ships inside the package. Theme files are
in [Theming](THEMING.md) and the utility generator behind `vibe css` in
[Vibe.UI.CSS](VIBE-UI-CSS.md).

## What `vibe init` writes

```text
vibe.json
Vibe/
  Base/
  Components/
  Configuration/
  Enums/
  Metadata/
  Services/
  Themes/                 (not with --no-theme)
  ServiceCollectionExtensions.cs
Components/vibe/
wwwroot/css/vibe-base.css
wwwroot/css/vibe-utilities.css
wwwroot/css/vibe-preflight.css
wwwroot/js/*.js
```

`vibe.json` records the project type, theme mode, component directory, CSS variable setting,
optional aliases and the CLI version that wrote the infrastructure. `Vibe/Components` holds the
types components share (`FormFieldContext`, `DialogContext`), not components.

Initialization adds the infrastructure namespaces to the project's `_Imports.razor`. The
component namespace is added only when the first component is installed, so a project that has
only been initialised still compiles.

`vibe-preflight.css` is copied but not linked: it restyles native HTML, so it is opt-in.

## Hosting topology

`ProjectService` reads project SDKs, package references, project references and `Program.cs`
to tell apart:

- generic Blazor projects;
- standalone Blazor WebAssembly projects;
- Blazor Server projects;
- hosted Blazor Web Apps; and
- the `.Client` side of a hosted Blazor Web App.

In a hosted Blazor Web App, components go into the client project by default, because
Interactive WebAssembly and Interactive Auto routes need them in the client assembly. Commands
run later from the Web App root find the initialised client project through its `vibe.json`.

`AddVibeUI()` must be registered in every process that renders components; a hosted app that
uses both render modes registers it in both `Program.cs` files. See
[Compatibility](Compatibility.md).

### Hosted CSS ownership

With `vibe init --with-css`, the CLI:

1. keeps copied component source in the client project;
2. adds `Vibe.UI.CSS` to the server project with `PrivateAssets="all"`;
3. sets the server scan root to the shared server/client parent; and
4. leaves the client project without a second CSS package reference.

This gives one server-owned `wwwroot/css/Vibe.UI.CSS` static asset and avoids duplicate static
web assets on repeat builds.

## Component registry and templates

`ComponentService.InitializeComponents()` is the registry. Each entry records:

- the command name and Razor component name;
- source category;
- description;
- component dependencies; and
- whether scoped CSS or JavaScript is expected.

The CLI project packs component templates by source category under `Templates/Components/`,
shared C# infrastructure under `Templates/Infrastructure/`, and all app-local JavaScript under
`Templates/wwwroot/js/`.

Components install into one flat directory, whatever their source category. `--output` puts a
component in a directory of the caller's choosing.

## JavaScript

Package components import modules from `_content/Vibe.UI/js/`. A source install has no such
path, so `ComponentService` rewrites those imports to `./js/` while copying the component, and
`vibe init` copies the matching files into the project's `wwwroot/js`. The chart and theme
scripts are copied only when those parts are selected (`--with-charts`, and not `--no-theme`).

## Package references

Some components need a package that is not Vibe.UI's own: `VibeGrid` and `VibeColumn` need
`Microsoft.AspNetCore.Components.QuickGrid`. `vibe add` and `vibe update` add a missing
reference to the project file at the version Vibe.UI is built with; under central package
management the version goes into `Directory.Packages.props`. A reference or version the project
already has is left alone. If the reference cannot be added, the command stops before it copies
any component.

## Change detection

The CLI records a SHA-256 hash of every component file it writes in `.vibe/checksums.json` and
compares the file with it to tell whether it was edited. Line endings are normalised first. A
file with no recorded hash that differs from this CLI's version counts as edited, because the
CLI cannot tell.

`vibe update` skips an edited component and `--force` replaces it after copying the old version
to `.vibe/backups/`. An edit to a component's markup or its stylesheet keeps both files, since
two versions of them do not belong together. The CLI never merges. What the user sees is
described in the [CLI readme](../src/Vibe.UI.CLI/README.cli.md).

## Source map

| Area                           | Source                                             |
| ------------------------------ | -------------------------------------------------- |
| Command registration           | `src/Vibe.UI.CLI/Program.cs`                       |
| Commands                       | `src/Vibe.UI.CLI/Commands/`                        |
| Component registry and copying | `src/Vibe.UI.CLI/Services/ComponentService.cs`     |
| Infrastructure plan            | `src/Vibe.UI.CLI/Services/InfrastructureInstaller.cs` |
| Project topology               | `src/Vibe.UI.CLI/Services/ProjectService.cs`       |
| Setup guidance                 | `src/Vibe.UI.CLI/Services/ProjectSetupGuidance.cs` |
| Razor imports                  | `src/Vibe.UI.CLI/Services/RazorImportsService.cs`  |
| Configuration                  | `src/Vibe.UI.CLI/Services/ConfigService.cs`        |
| Change detection and backups   | `src/Vibe.UI.CLI/Services/FileChangeDetector.cs`, `ComponentEditCheck.cs` |
| Theme files                    | `src/Vibe.UI.CLI/Theming/`                         |
| Packaged template definition   | `src/Vibe.UI.CLI/Vibe.UI.CLI.csproj`               |

## Development validation

Run the CLI tests:

```bash
dotnet test tests/Vibe.UI.CLI.Tests/Vibe.UI.CLI.Tests.csproj --configuration Release
```

Validate the packed tool and generated consumers:

```powershell
dotnet pack src/Vibe.UI.CLI/Vibe.UI.CLI.csproj --configuration Release --output packages
pwsh scripts/Validate-LocalPackages.ps1 -PackagesPath ./packages
```

The package validator installs the packed global tool, checks required template assets, builds
a source-installed JavaScript component, and builds a fresh hosted Web App twice with
server-owned CSS.

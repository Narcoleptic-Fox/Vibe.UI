# Vibe.UI CLI

`Vibe.UI.CLI` is a .NET 10 global tool that copies Vibe.UI component source into
a Blazor project. The consuming project owns the copied Razor, CSS, C#, and
JavaScript files; a `Vibe.UI` package reference is not required for the source
installation workflow.

The beta tool and generated package workflow require the .NET 10 SDK.

## Installation

```bash
dotnet tool install --global Vibe.UI.CLI --version 1.0.0-beta
```

The executable command is `vibe`.

## Commands

| Command                   | Purpose                                                    | Important options                                                                          |
| ------------------------- | ---------------------------------------------------------- | ------------------------------------------------------------------------------------------ |
| `vibe init`               | Detect the project shape and install shared infrastructure | `--path`, `--yes`, `--minimal`, `--no-theme`, `--with-charts`, `--with-css`, `--theme <file>` |
| `vibe theme apply <file>` | Write a theme file into `vibe-base.css`, with validation and a contrast report | `--path`                                                                     |
| `vibe add [component]`    | Install a component and its declared dependencies          | `--path`, `--yes`, `--overwrite`, `--name`, `--output`                                     |
| `vibe list`               | List registered components by category                     | none                                                                                       |
| `vibe update [component]` | Refresh one component or all installed components, keeping the ones you edited | `--path`, `--yes`, `--force`, `--diff`                                                     |
| `vibe css [path]`         | Scan or generate utility CSS                               | `--output`, `--with-base`, `--prefix`, `--watch`, `--verbose`, `--scan-only`, `--patterns`, `--fail-on-unknown`, `--ignore` |

Use `vibe <command> --help` for the executable's current option descriptions.

## Initialization output

The default initialization creates:

```text
vibe.json
Vibe/
  Base/
  Configuration/
  Enums/
  Services/
Components/vibe/
wwwroot/css/vibe-base.css
wwwroot/css/vibe-utilities.css
wwwroot/js/*.js
```

`vibe.json` records the project type, theme mode, component directory, CSS
variable setting, and optional aliases. The default component directory created
by `vibe init` is `Components/vibe`.

Initialization updates the project-level `_Imports.razor` with infrastructure
namespaces. The component namespace is added only after the first component is
installed, which keeps an init-only project compilable.

## Hosting topology

`ProjectService` inspects project SDKs, package references, project references,
and `Program.cs` signals to distinguish:

- generic Blazor projects;
- standalone Blazor WebAssembly projects;
- Blazor Server projects;
- hosted Blazor Web Apps; and
- the `.Client` side of a hosted Blazor Web App.

For a hosted Blazor Web App, source components are installed into the client
project by default because Interactive WebAssembly and Interactive Auto routes
must include them in the client assembly. Commands run later from the Web App
root resolve the initialized client project through its `vibe.json` file.

Register `AddVibeUI()` in every process that renders Vibe.UI components. A
hosted application that uses both server and client render modes normally
registers it in both `Program.cs` files. See [Compatibility](Compatibility.md)
for the complete server/client setup.

### Hosted CSS ownership

With `vibe init --with-css`, the CLI:

1. keeps copied component source in the client project;
2. adds `Vibe.UI.CSS` to the server project with `PrivateAssets="all"`;
3. sets the server scan root to the shared server/client parent; and
4. leaves the client project without a second CSS package reference.

This produces one server-owned `wwwroot/css/Vibe.UI.CSS` static asset and avoids
duplicate static web assets during repeat builds.

### Strict CSS validation

Use strict scanning in application CI:

```bash
vibe css . --scan-only --fail-on-unknown
```

Intentional component or theme hooks that use the `vibe-` prefix can be listed
explicitly with `--ignore "vibe-theme-hook,vibe-app-shell"`. Strict generation
returns a non-zero exit code before modifying the existing output file.

## Theme files

A theme file holds a team's own colors. It is one JSON file, kept in the team's
repository and applied with either command:

```bash
vibe init --theme brand.json         # a new project
vibe theme apply brand.json          # an initialised project
```

The format is that of the built-in themes in [`themes/`](../themes): a `name`,
then `light` and `dark`, each mapping a token (the part after `--vibe-`) to an
`hsl(H S% L%)` value:

```json
{
  "name": "brand",
  "light": { "background": "hsl(0 0% 100%)", "foreground": "hsl(220 20% 12%)" },
  "dark": { "background": "hsl(220 20% 8%)", "foreground": "hsl(0 0% 96%)" }
}
```

That example is shortened and would be refused: a file must define every token
the built-in themes define, in both modes. Start from a copy of
[`tide.json`](../themes/tide.json), change its `name` and remove
`"default": true`.

**What is written.** Only the lines between the `vibe:colors` markers in
`wwwroot/css/vibe-base.css` change. Applying the same file twice gives the same
stylesheet. `vibe update --infrastructure` leaves the stylesheet alone.

**What is refused.** `vibe theme apply` writes nothing, and names the problem,
when:

- the file is missing, is not valid JSON, or has no `name`, `light` or `dark`;
- a token is missing, appears twice, or is not lowercase letters, digits and
  hyphens;
- a value is not an `hsl(H S% L%)` color; or
- the stylesheet is missing, has no markers, or still ends with a color block
  that an older `vibe init` appended.

**Contrast.** Token pairs under WCAG 2 AA (4.5:1 for text, 3:1 for control
boundaries and the focus ring) are printed with their ratio. This is a warning;
the theme is applied anyway.

A `ThemeProvider` in the app writes its configured base color over the
stylesheet, so leave it out when the colors come from a theme file.

## Component registry and templates

`ComponentService.InitializeComponents()` is the registry for the 111 source
components. Each entry records:

- the command name and Razor component name;
- source category;
- description;
- component dependencies; and
- whether scoped CSS or JavaScript is expected.

The CLI project packs component templates by source category under
`Templates/Components/`, shared C# infrastructure under
`Templates/Infrastructure/`, and all app-local JavaScript under
`Templates/wwwroot/js/`.

Component files install into a flat consumer directory by default, independent
of their source category. `--output` opts into a consumer-defined directory.

## JavaScript source installation

Package components import modules from `_content/Vibe.UI/js/`. A source install
does not use the package static-web-asset path, so `ComponentService` rewrites
those imports to `./js/` while copying the component. `vibe init` copies the
matching JavaScript files into the application's `wwwroot/js` directory.

`--with-charts` copies the Vibe.UI chart interop module. The application must
still load Chart.js itself; see [Charts](CHARTS.md).

## Package references

Some components need a package that is not Vibe.UI's own: `VibeGrid` and
`VibeColumn` need `Microsoft.AspNetCore.Components.QuickGrid`. `vibe add` and
`vibe update` add a missing reference to the project file, at the version Vibe.UI
is built with. Under central package management the version goes into
`Directory.Packages.props`. A reference or version the project already has is
left alone. If the reference cannot be added, the command stops before it copies
any component.

## Overwrite safety

The CLI records a SHA-256 hash of every component file it writes in
`.vibe/checksums.json`, and compares the file with it to tell whether you edited
it. Commit that file. Different line endings do not count as an edit.

`vibe update` replaces components you have not edited. It skips one you have:

- An edit to the markup or the stylesheet keeps both, since two versions of them
  do not belong together. Neither packages nor components that only the new
  version needs are added for it.
- It shows how your file differs from this CLI's version, up to 40 lines a file.
  `--diff` shows all of them. If this CLI has nothing newer than what you edited,
  it says so in one line.
- `vibe update <component> --force` replaces it. Your version is copied to
  `.vibe/backups/` first. `vibe update --force` does this for every component.
- A file that has no recorded hash and differs from this CLI's version is treated
  as edited, because the CLI cannot tell.

`--yes` answers the confirmation question; it does not replace edited files.

The CLI does not merge your changes into a new version. A component that is
updated can also need something new from one that was skipped, so build after an
update that skipped any.

`vibe add` leaves files that already exist alone. With `--overwrite` it replaces
them, and copies edited ones to `.vibe/backups/` first.

## Architecture map

| Area                           | Source                                             |
| ------------------------------ | -------------------------------------------------- |
| Command registration           | `src/Vibe.UI.CLI/Program.cs`                       |
| Commands                       | `src/Vibe.UI.CLI/Commands/`                        |
| Component registry and copying | `src/Vibe.UI.CLI/Services/ComponentService.cs`     |
| Project topology               | `src/Vibe.UI.CLI/Services/ProjectService.cs`       |
| Setup guidance                 | `src/Vibe.UI.CLI/Services/ProjectSetupGuidance.cs` |
| Razor imports                  | `src/Vibe.UI.CLI/Services/RazorImportsService.cs`  |
| Configuration                  | `src/Vibe.UI.CLI/Services/ConfigService.cs`        |
| Change detection and backups   | `src/Vibe.UI.CLI/Services/FileChangeDetector.cs`, `ComponentEditCheck.cs` |
| Packaged template definition   | `src/Vibe.UI.CLI/Vibe.UI.CLI.csproj`               |

## Development validation

Run the CLI tests:

```bash
dotnet test tests/Vibe.UI.CLI.Tests/Vibe.UI.CLI.Tests.csproj --configuration Release
```

Validate the actual packed tool and generated consumers:

```powershell
dotnet pack src/Vibe.UI.CLI/Vibe.UI.CLI.csproj --configuration Release --output packages
pwsh scripts/Validate-LocalPackages.ps1 -PackagesPath ./packages
```

The package validator installs the packed global tool, checks required template
assets, builds a source-installed JavaScript component, and builds a fresh
hosted Web App twice with server-owned CSS.

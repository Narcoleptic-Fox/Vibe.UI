# Vibe.UI documentation

This directory is the canonical home for project documentation. The source code,
tests, and shipping project files remain the authority when documentation and
implementation disagree. Each component's own reference, with live examples, is on the
[docs site](https://narcoleptic-fox.github.io/Vibe.UI/).

## Using Vibe.UI

- [Repository README](../README.md) - status, building from source, first use, and project navigation
- [Upgrading](UPGRADING.md) - what changed since `1.0.0-alpha1` and what to write instead
- [CSS setup](CSS-SETUP.md) - which stylesheets an app links, and troubleshooting
- [Theming](THEMING.md) - tokens, the built-in themes, dark mode, and the three ways to change colors
- [Hosting compatibility](Compatibility.md) - standalone WebAssembly and each Blazor Web App render mode
- [CLI readme](../src/Vibe.UI.CLI/README.cli.md) - the `vibe` commands and their options
- [Testing](TESTING.md) - bUnit setup for an app that uses the packages
- [Accessibility](ACCESSIBILITY.md) - semantics, focus, keyboard, validation, and live-region patterns

## What the beta promises

- [Component beta profile](Vibe.UI.ComponentBetaProfile.md) - behavior guaranteed by `1.0.0-beta`
- [CSS beta core profile](Vibe.UI.CSS.CoreProfile.md) - utility and variant contract for `1.0.0-beta`

## How it is built

- [Architecture](ARCHITECTURE.md) - stylesheets, the component base, typed inputs, metadata, forms, the grid, dialogs, services
- [CLI internals](CLI.md) - what `vibe init` writes, project detection, templates, change detection
- [Vibe.UI.CSS](VIBE-UI-CSS.md) - scanner, generator, MSBuild integration, and hosted ownership
- [Visual regression](VISUAL-REGRESSION.md) - reviewed screenshot scope, comparison policy, and update workflow
- [Theme definitions](../themes/README.md) - where every color is defined and how the generated files are checked

## Documentation rules

1. Put durable repository documentation in `docs/`.
2. Keep the root `README.md` focused on installation, first use, and project navigation.
3. Keep package readmes under `src/` self-contained because they ship inside NuGet packages.
4. A component's reference belongs on its docs site page, not in a Markdown file here.
5. Link to source and tests instead of copying implementation details that will drift.
6. Update this index when adding or removing a document.

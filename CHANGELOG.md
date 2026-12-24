# Changelog

Changes to the four Vibe.UI packages, which are released together at one version: `Vibe.UI`,
`Vibe.UI.CSS`, `Vibe.UI.CLI` and `Vibe.UI.FluentValidation`.

## 1.0.0-beta (unreleased)

The first beta. Compared with `1.0.0-alpha1`, the newest version on NuGet. Many of these changes
break code written for the alpha; [Upgrading from 1.0.0-alpha1](docs/UPGRADING.md) says what to do
about each.

### Changed (breaking)

- All packages target .NET 10. The alphas targeted .NET 9.
- `Input`, `Combobox`, `RadioGroup` and `ToggleGroup` are generic over the type they bind, instead
  of binding only strings.
- `Input` has one look, with the label above the box. `Variant` and `InputVariant` are removed.
- `FormField` takes `For` instead of `ValidationFor`, and reads its label, description and required
  marker from the model.
- `Form` no longer shows a validation summary or runs the browser's own validation unless asked to.
- `IDialogService` answers are typed. `ShowAsync` replaces `ShowCustomAsync`, and
  `ShowPromptAsync` returns `null` when it is cancelled.
- `IDialogService` and `IToastService` are scoped instead of singletons.
- The built-in color schemes are Tide (the default), Ink and Dune. Slate, Gray, Zinc, Neutral, Stone
  and Blue are removed.
- `Sidebar.Open`, `Close` and `Toggle` return a `Task`.

### Removed (breaking)

- Components: `DataTable`, `ValidatedInput`, `Sonner`, `Divider`, `Drawer`, `Radio`,
  `VirtualScroll`.
- `DataTableExporter`.

### Added

- `VibeGrid` and `VibeColumn`: a data grid over Microsoft's QuickGrid that pages and sorts through a
  provider.
- `PropertyInput`: one form field from one model property. The control, label, required marker and
  limits come from the property.
- `Vibe.UI.FluentValidation`, a new package that reads labels, required markers and limits from
  FluentValidation validators and writes their errors into the form.
- `Select` binds typed values, and the bound inputs tell the form's `EditContext` when they change.
- `Size` on `Select`, `Combobox`, `DatePicker` and `MultiSelect`. Single-line inputs are 32, 40 or
  48 pixels high at Small, Medium and Large.
- `Link` marks itself as the current page with `Match`.
- CLI: `vibe theme apply`, `vibe init --theme` and `--with-fluentvalidation`, and
  `vibe update --infrastructure`.
- CSS generator: `--fail-on-unknown`, `--ignore` and the opt-in `--with-preflight`, each with an
  MSBuild property.

### Fixed

- On Blazor Server, a dialog or toast opened by one user was shown to every user of that server.
- `vibe add` copies every component and package that a component needs to compile.
- Refreshing a project that `1.0.0-alpha1` set up no longer leaves each service in it twice, which
  did not compile.

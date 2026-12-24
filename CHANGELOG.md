# Changelog

Changes to the four Vibe.UI packages, which are released together at one version: `Vibe.UI`,
`Vibe.UI.CSS`, `Vibe.UI.CLI` and `Vibe.UI.FluentValidation`.

## Unreleased

## 1.0.0-beta (2026-12-24)

The first beta. Compared with `1.0.0-alpha1`, the last alpha. Many of these changes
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
- `Combobox` with `AllowFreeText` also takes the text as its value when focus leaves the box. Every
  `Combobox` closes its list then, and drops an unfinished search.
- `vibe update` skips a component you edited and shows how it differs, instead of replacing it.
  `--force` replaces it after copying your version to `.vibe/backups`; `--diff` shows every line.
- `IDialogService` answers are typed. `ShowAsync` replaces `ShowCustomAsync`, and
  `ShowPromptAsync` returns `null` when it is cancelled.
- `IDialogService` and `IToastService` are scoped instead of singletons.
- The built-in color schemes are Tide (the default), Ink and Dune. Slate, Gray, Zinc, Neutral, Stone
  and Blue are removed.
- `Sidebar.Open`, `Close` and `Toggle` return a `Task`.
- `RichTextEditor` shows its content as text unless `RenderTrustedHtml` is set.
- A custom theme color or `BorderRadius` that is not a CSS color or length throws.
- `vibe add --name` takes only a valid component name.
- Clicking a date box of `DateRangePicker`, or pressing Enter in it, no longer opens the calendar,
  because the boxes take typing. The calendar button and the down arrow open it.

### Removed (breaking)

- Components: `DataTable`, `ValidatedInput`, `Sonner`, `Divider`, `Drawer`, `Radio`,
  `VirtualScroll`.
- `DataTableExporter`.

### Added

- `VibeGrid` and `VibeColumn`: a data grid over Microsoft's QuickGrid that pages and sorts through a
  provider. It draws a skeleton while the first page loads, and has messages for no rows and for a
  provider that throws, with a button to try again. Optional: a choice of page size, a toolbar, a
  header that stays while the rows scroll, and columns the user can resize.
- `PropertyInput`: one form field from one model property. The control, label, required marker and
  limits come from the property.
- `PropertyValue`: a property's label and value in one line, from the same metadata as
  `PropertyInput`.
- `Vibe.UI.FluentValidation`, a new package that reads labels, required markers and limits from
  FluentValidation validators and writes their errors into the form.
- `Select` binds typed values, and the bound inputs tell the form's `EditContext` when they change.
- `Size` on `Select`, `Combobox`, `DatePicker` and `MultiSelect`. Single-line inputs are 32, 40 or
  48 pixels high at Small, Medium and Large.
- `DateRangePicker` takes typed dates, and tells the form around it when a date changes.
- `ShowConfirmAsync` and `ShowPromptAsync` take a `DialogTone` for the color of the OK button.
  `ShowPromptAsync` can require an answer, and Enter gives it.
- `Link` marks itself as the current page with `Match`.
- CLI: `vibe theme apply`, `vibe init --theme` and `--with-fluentvalidation`, and
  `vibe update --infrastructure`.
- CSS generator: `--fail-on-unknown`, `--ignore` and the opt-in `--with-preflight`, each with an
  MSBuild property.

### Fixed

- On Blazor Server, a dialog or toast opened by one user was shown to every user of that server.
- `vibe add` and `vibe update` bring every component and package that a component needs to compile.
- `vibe update` no longer stops at a component of your own in the components folder.
- `MultiSelect` draws only the options near view when more than 50 match, and its list scrolls to
  follow the arrow keys. Up with nothing highlighted goes to the last option.
- Tab leaves a `TransferList`. It held keyboard users in place.
- The close button on a toast from `IToastService` works with the mouse. The toast waits while it is
  pointed at or has focus, and only errors and warnings interrupt a screen reader. A duration of 0
  keeps it open until it is closed.
- `Calendar` and `TreeView` move with the arrow keys, Home and End, and take one press of Tab.
  Enter on a nested tree item no longer selects its parent too.
- `Tooltip` adds no tab stop of its own around a button or link, describes that control to a screen
  reader, stays while the pointer is on it, and wraps long text.
- `NotificationCenter` takes focus when it opens and gives it back on Escape.
- Windows high contrast themes show focus and which option is on, checked or selected, in every
  input, both calendars, `Tabs`, `Stepper`, `Progress`, `Pagination` and the sort arrow of
  `VibeGrid`. More components follow the reduced motion setting.
- An indeterminate `Checkbox` shows its dash natively, and a `Checkbox` without a label is easier to
  hit: its target is 24 pixels wide. `Tag` text has enough contrast.
- `EmptyState` has the styles its title, description, icon and action were missing.
- `DropdownMenu`, `Popover`, `DatePicker`, `DateRangePicker`, `ColorPicker`, `Tooltip`, `HoverCard`,
  and the lists of `Combobox`, `MultiSelect`, `Mentions` and `TagInput` open above the page, so a
  scrolling or clipping parent, such as a dialog, no longer cuts them off. They open on the opposite
  side when there is no room on their own, and stay inside the window.
- The suggestions of `TagInput` match what is typed, follow the arrow keys, and close on Escape and
  when focus leaves. Enter in it no longer submits the form, and the separator is not left in the box.
- `Pagination` keeps focus on the arrow that reaches the first or last page. Focus went back to the
  top of the page.
- Escape in an open list, calendar or menu inside a dialog, sheet or popover closes only that. It
  closed the whole dialog, with what had been typed in it.
- The suggestions of `Mentions` stay closed after Escape when the page around it renders.
- Escape closes a `Popover` whose `IsOpen` is not bound.
- Opening the calendar of a `DatePicker` or `DateRangePicker` with Space or Down no longer scrolls
  the page.
- `DateRangePicker` shows the range the page passes back, so a page that turns a range down keeps
  its own.
- A click is no longer lost when leaving a field makes its message appear or go and the form moves.
- Enter that picks an option in `MultiSelect` or `Combobox` no longer submits the form around it.
- Focus on a `Combobox` no longer marks an option as active, which made NVDA read that option in
  place of the box's label and role. The list opens with nothing highlighted unless a value is selected, so Enter
  right after focus picks nothing. Typing or an arrow key highlights an option.
- A `TreeView` item is named by its label alone, and its expand button and checkbox are no longer
  tab stops of their own. The arrow keys expand it and Space selects it.
- `Pagination` no longer gives a screen reader "current page" twice, and the chosen star of a
  `Rating` is named like "3.5 out of 5 stars". A `KanbanBoard` card is named by its visible title.
- Refreshing a project that `1.0.0-alpha1` set up no longer leaves each service in it twice, which
  did not compile.

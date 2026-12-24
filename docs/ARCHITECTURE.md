# Vibe.UI architecture

*Last checked against the source 2026-12-24.*

How the library is put together: the stylesheets, the component base class, the shared enums,
how a property becomes a labelled field, the grid, links, dialogs and the services behind them.
Every type, parameter and file named here exists on `main`; where a section points to another
document, that document is the reference and this one does not repeat it.

## Contents

1. [Stylesheets](#stylesheets)
2. [Component base and ClassBuilder](#component-base-and-classbuilder)
3. [Shared enums and sizes](#shared-enums-and-sizes)
4. [Typed inputs](#typed-inputs)
5. [Property metadata](#property-metadata)
6. [Forms](#forms)
7. [VibeGrid](#vibegrid)
8. [Link](#link)
9. [Dialogs](#dialogs)
10. [Services and their lifetimes](#services-and-their-lifetimes)
11. [Themes](#themes)
12. [CLI](#cli)

---

## Stylesheets

| Layer | File | Holds |
| --- | --- | --- |
| Preflight (opt-in) | `src/Vibe.UI/wwwroot/css/vibe-preflight.css` | a Tailwind-style reset of native elements across the page; not part of `vibe-base.css`, linked only by apps that want it |
| Tokens | `src/Vibe.UI/wwwroot/css/vibe-base.css` | colors (light in `:root`, dark in `.dark`), radii, font sizes, line heights, shadows, transitions, control heights, keyframes, a `prefers-reduced-motion` rule |
| Utilities | `src/Vibe.UI/wwwroot/css/vibe-utilities.css` | the spacing scale `--vibe-spacing-0` to `-8` and the prebuilt `vibe-*` utility classes |
| Component | `*.razor.css` next to each component | that component's rules, scoped by Blazor CSS isolation |

How a consumer links these, including the scoped bundle, is in [CSS-SETUP.md](CSS-SETUP.md).
The utility generator is `Vibe.UI.CSS`; its contract is the
[CSS core profile](Vibe.UI.CSS.CoreProfile.md).

### Tokens

The color block in `vibe-base.css` is generated from the default theme in
[`themes/`](../themes/README.md) and must not be edited by hand; a test regenerates and
compares it. The token names follow shadcn/ui (`--vibe-background`, `--vibe-primary`,
`--vibe-muted-foreground`, and so on), plus Vibe's role tokens (`--vibe-sunken-border`,
`--vibe-link`, the `-text` and `-soft` status pairs). The full list and their meaning are in
[THEMING.md](THEMING.md).

Single-line controls share one height scale:

| Token | Value | Used by `Size=` |
| --- | --- | --- |
| `--vibe-control-height-sm` | `2rem` (32 px) | `Small` |
| `--vibe-control-height-md` | `2.5rem` (40 px) | `Medium` (default) |
| `--vibe-control-height-lg` | `3rem` (48 px) | `Large` |

Button, Input, Select, Combobox, DatePicker and DateRangePicker read these. Every use carries
its own fallback, for example `height: var(--vibe-control-height-md, 2.5rem)`, so a project
whose vendored `vibe-base.css` predates the tokens still gets the right heights. Labels sit
above the box; there are no floating labels. Small and Medium text is 16 px below 768 px wide
(so iOS does not zoom on focus) and 14 px from 768 px up; Large is 16 px.

### Scoped component styles

A component's own rules live in its `.razor.css`. They are written against the component's
`vibe-` class names and the tokens, never against literal colors. A rule that has to reach an
element rendered by a child component needs `::deep`.

Class names follow one pattern:

| Kind | Form | Example |
| --- | --- | --- |
| Root | `vibe-{component}` | `vibe-button` |
| Variant or size | `vibe-{component}-{value}` | `vibe-button-primary`, `vibe-button-large` |
| State | `vibe-{component}-{state}` | `vibe-button-loading` |
| Part | `vibe-{component}-{part}` | `vibe-input-label` |

The scanner in `Vibe.UI.CSS` reads the `.razor.css` selectors and a versioned manifest of
reserved runtime class names, so these are not reported as unknown utilities in strict mode.

---

## Component base and ClassBuilder

Components inherit `Vibe.UI.Base.VibeComponent` (`src/Vibe.UI/Base/VibeComponent.cs`), which
gives every component:

| Member | What it does |
| --- | --- |
| `Class` | a parameter for the caller's classes |
| `AdditionalAttributes` | captures unmatched attributes; spread it on the root element |
| `ComponentClass` | abstract: the component's own classes |
| `CombinedClass` | `ComponentClass` followed by `Class`; put it on the root element |
| `CombineClasses(params string?[])` | joins non-empty class strings |

Because `CombinedClass` already appends `Class`, a component's `ComponentClass` should not add
`Class` itself, or the caller's classes appear twice.

`ClassBuilder` (`src/Vibe.UI/Base/ClassBuilder.cs`) is a `readonly struct`: every call returns a
new builder, and it converts to `string` implicitly.

| Method | Adds |
| --- | --- |
| `Add(className)` | the class; null or whitespace is ignored |
| `AddIf(className, bool)` | the class when the condition is true |
| `AddWhen(className, Func<bool>)` | the class when the function returns true; the function runs at once |
| `AddVariant(prefix, enumValue)` | `{prefix}-{value}` with the value lower-cased |
| `AddClass(userClass)` | same as `Add`, for naming intent |
| `Build()` | the classes joined with spaces |

Button's, from `src/Vibe.UI/Components/Inputs/Button.razor`:

```csharp
protected override string ComponentClass => new ClassBuilder()
    .Add("vibe-button")
    .AddVariant("vibe-button", EffectiveVariant)
    .AddVariant("vibe-button", EffectiveSize)
    .AddIf("vibe-button-full-width", FullWidth)
    .AddIf("vibe-button-loading", Loading)
    .AddWhen("vibe-button-icon-only", () => Icon != null && ChildContent == null)
    .Build();
```

`EffectiveVariant` and `EffectiveSize` are the parameters checked with `Enum.IsDefined`, falling
back to the default, so an out-of-range cast never produces a class with no rules.

---

## Shared enums and sizes

`src/Vibe.UI/Enums/`:

| Enum | Values | Read by |
| --- | --- | --- |
| `ComponentSize` | `Small`, `Medium`, `Large` | Button, Input, Select, MultiSelect, Combobox, DatePicker, DateRangePicker |
| `ButtonVariant` | `Primary`, `Secondary`, `Destructive`, `Outline`, `Ghost`, `Link` | Button |
| `AlertVariant` | `Default`, `Destructive`, `Success`, `Info`, `Warning` | Alert |
| `DialogTone` | `Primary`, `Warning`, `Destructive` | the dialog service's confirm and prompt |
| `CardVariant` | `Default`, `Elevated`, `Outlined`, `Interactive` | Card |
| `TagSize`, `TagVariant` | | Tag |
| `RadioGroupOrientation` | `Horizontal`, `Vertical` | RadioGroup |
| `ToggleGroupType`, `ToggleGroupOrientation`, `ToggleGroupSize` | | ToggleGroup |
| `Orientation` | `Horizontal`, `Vertical` | no component yet |
| `Position` | `Top`, `Bottom`, `Left`, `Right` and the four corners | no component yet |

Other components keep their own enums next to them (`LinkVariant` in `Link.razor`,
`CarouselOrientation`, `TimelinePosition`).

A component with a size takes `ComponentSize Size` defaulting to `Medium`, falls back to
`Medium` for an undefined value, and adds the class with
`AddVariant("vibe-{component}", EffectiveSize)`.

---

## Typed inputs

Value controls are generic over the bound type, so a page binds its model's property directly:

- `Input<TValue>` (`Components/Inputs/Input.razor`) is the one single-line input. It converts
  text to and from `string`, the numeric types, `DateTime`, `DateTimeOffset`, `DateOnly`,
  `TimeOnly` and `Guid`, and reports a value it cannot parse through `ParsingErrorMessage` and
  the `EditContext`. `@bind-Value` infers `TValue`; an input with no binding has to name it:
  `<Input TValue="string" ... />`.
- `Select<TValue>`, `Combobox<TValue>`, `RadioGroup<TValue>` and `ToggleGroup<TValue>` bind a
  typed value. Given an enum and no options, `Select` builds them from its members.
  `Combobox` with `AllowFreeText` is a text box with suggestions: the text is the value on Enter
  and when focus leaves the box.

`InputVariant` and floating labels were removed. `Label` renders above the box.

---

## Property metadata

`PropertyInput`, `PropertyValue`, `FormField For=` and `VibeColumn` ask one service,
`IPropertyMetadataResolver` (`src/Vibe.UI/Metadata/`), for a property's label, description,
placeholder, required marker, length and range limits, format, data type and control. The
resolver asks every registered `IPropertyMetadataProvider` in `Order`, and each provider only
fills what the ones before it left empty. A parameter given at the call site overrides all of
them.

```mermaid
flowchart TD
    C["call-site parameter<br/>Label=, Required=, Maximum= ..."] -->|unset| P
    P["model profile, Order 100<br/>AddVibeMetadata(o => o.Model&lt;T&gt;(...))"] -->|unset| F
    F["FluentValidation rules, Order 200<br/>only after AddVibeFluentValidation()"] -->|unset| D
    D["DataAnnotations, Order 300<br/>Display, Required, StringLength, Range, DisplayFormat, DataType"] -->|unset| N
    N["convention, Order 400<br/>FirstName becomes First name"]
```

The orders are the constants in `PropertyMetadataOrder`. `AddVibeUI()` registers the profile,
DataAnnotations and convention providers; the FluentValidation provider is in the separate
`Vibe.UI.FluentValidation` project and is registered by `services.AddVibeFluentValidation()`.
That project's `<FluentValidator />` writes the validator's errors into the form's
`EditContext`, beside any DataAnnotations errors.

A profile is written in C#, once per model. From `tests/Vibe.UI.Tests/Components/DataGrid/VibeColumnTests.cs`:

```csharp
services.AddVibeMetadata(m =>
    m.Model<Item>(item => item.Property(x => x.Name).Label("Part"))
);
```

The resolver caches per model type and property and is a singleton, so it is safe on
Interactive Server where one instance serves every circuit.

---

## Forms

`Form<TForm>` (`Components/Form/Form.razor`, `TForm : class, new()`) wraps Blazor's `EditForm`.
It creates an `EditContext` for `Model` and keeps it while the same model instance is passed;
passing a different instance creates a new one (as `EditForm` itself does). An `EditContext`
parameter is used as given. A `DataAnnotationsValidator` is rendered unless
`EnableDataAnnotationsValidator="false"`.

The form shows the validator's messages, not the browser's: it writes `novalidate` unless
`NativeValidation="true"`, so an empty required field (which still carries `required` for
assistive technology) does not stop the submit with the browser's own bubble. Each field shows
its own message; `ShowValidationSummary` defaults to `false`, and `true` adds a
`ValidationSummary` at the top.

`PropertyInput<TValue>` is one field in one line:

```razor
<PropertyInput Id="pi-name" For="() => signup.Name" />
<PropertyInput Id="pi-team-size" For="() => signup.TeamSize" Label="Seats needed" Maximum="50" />
<PropertyInput Id="pi-billing" For="() => signup.Billing" Control="typeof(RadioGroup<BillingCycle>)" />
```

(from `samples/Vibe.UI.Docs/Pages/Components/PropertyInputView.razor`). It picks the control
from the property's type:

| Property type | Control |
| --- | --- |
| a control named by `Control` or the profile | that component |
| `bool` | Checkbox |
| `bool?`, an enum | Select |
| `string` with `DataType.MultilineText` | TextArea |
| `string`, numbers, dates and times, `Guid` | `Input<TValue>` |
| anything else | throws, naming the property and asking for `Control` |

It writes the value into the model in place, through a compiled setter that also writes
`init`-only properties, so a form can bind a record with `init` setters without copying it.
The form then renders once per committed change, so content that depends on another field
stays current. `FormField For=` gives the same label, description, required marker and error
around a control you write yourself.

`PropertyValue<TValue>` is the read-only counterpart, for a page that shows a record:
`<PropertyValue For="() => item.CreatedOn" />` writes the label and the value, formatted by the
property's metadata. Child content draws the typed value in its place, such as a `Badge`.

---

## VibeGrid

`VibeGrid<TGridItem>` (`Components/DataDisplay/VibeGrid.razor`) is Microsoft's QuickGrid with
the theme, a paginator and server paging. The columns are QuickGrid's own child content.

```razor
<VibeGrid TGridItem="Shipment" ItemsProvider="ProvideShipments" ShowPagination="false" AriaLabel="Shipments">
    <VibeColumn Property="shipment => shipment.OrderNumber" />
    <VibeColumn Property="shipment => shipment.ShippedOn" />
    <VibeColumn Property="shipment => shipment.Weight" Align="Align.End" />
</VibeGrid>
```

(from `samples/Vibe.UI.Docs/Pages/Components/VibeGridView.razor`).

- **Provider.** `ItemsProvider` takes a `VibeGridRequest` (`Page` from zero, `PageSize`,
  `SortBy` as a property name, `SortDescending`, `CancellationToken`) and returns a
  `VibeGridPage<T>` (`Items`, from any `IEnumerable<T>`, and `TotalCount`). It is called once per different question; call
  `RefreshAsync()` when something outside the grid, such as a filter, changes the answer.
- **No rows.** Until the first answer the rows are a skeleton; later the old rows stay, dimmed.
  An answer with no rows shows `EmptyText` or `EmptyContent`. A provider that throws shows
  `ErrorText` with a button to try again, or `ErrorContent` (given a `VibeGridError`); the
  exception is logged under `Vibe.UI.VibeGrid` and does not reach an error boundary.
- **Prerendering.** The page fetched while the server prerenders is kept as JSON and used by
  the interactive render, so the provider is not called twice. Two grids of one row type on a
  page need different `StateKey`s; `KeepPrerenderedPage="false"` turns it off.
  All public properties of a row are kept, shown or not, and with the WebAssembly and Auto render
  modes the browser can read them. Use a row type that holds only what the user may see.
- **Columns.** `VibeColumn<TGridItem, TProp>` is QuickGrid's `PropertyColumn` with its title and
  format taken from the property metadata when the call site sets none. `Href` makes the cell a
  real link that covers its row: click, keyboard, middle click and "open in new tab" all work.
  A row for which `Href` returns null or empty is plain text. Child content draws the cell in
  place of the property's text, given the row.
- **List page options.** All off by default. `Toolbar` is a slot above the table.
  `PageSizeOptions` offers page sizes; `@bind-PageSize` follows the choice. `MaxHeight` makes the
  rows scroll under a header that stays. `ResizableColumns` puts a handle on each column's edge,
  for a pointer or the arrow keys. `wwwroot/js/vibe-grid.js` does the resizing without calling
  .NET, in a layer beside QuickGrid's table and not in it.
- **Narrow screens.** At 640 px and under, a table wider than the grid scrolls sideways inside
  it. The scroll box takes focus so the keyboard can scroll it, and is named by `AriaLabel`.

The string-keyed `DataTable` was removed. Plain `Table` stays for static markup.

---

## Link

`Link` (`Components/Navigation/Link.razor`) takes `Match` (`NavLinkMatch?`). Set, the link
marks itself `aria-current="page"` and `vibe-link-current` when the address matches, and
updates on every navigation; the matching is Blazor's own `NavLink`. Unset, it ignores the
address. `LinkVariant.Nav` is the style for navigation lists.

---

## Dialogs

Two ways to show a dialog:

**Declared on the page.** `Dialog` (with `Header`, `ChildContent` and `Footer` slots), or the
composed parts `DialogRoot`, `DialogTrigger`, `DialogContent`, `DialogHeader`, `DialogTitle`,
`DialogDescription`, `DialogFooter` and `DialogClose`. `DialogRoot` and `Dialog` take
`@bind-IsOpen`, `CloseOnOutsideClick` and `CloseOnEscape` (both default `true`) and
`AriaLabel`. `DialogRoot` cascades a `DialogContext` to its parts.

**From code.** `IDialogService` (`src/Vibe.UI/Services/Dialog/`):

| Method | Returns |
| --- | --- |
| `ShowAlertAsync(title, message)` | when closed |
| `ShowConfirmAsync(title, message, okText, cancelText, tone)` | `true` only for OK |
| `ShowPromptAsync(title, message, defaultValue, okText, cancelText, required, tone)` | the text, or null when dismissed |
| `ShowAsync<TDialog, TResult>(title, parameters)` | `DialogResult<TResult>` |
| `ShowAsync<TResult>(title, RenderFragment<DialogHandle<TResult>>)` | `DialogResult<TResult>` |

A dialog component implements `IDialogContent<TResult>` and is given a `DialogHandle<TResult>`;
it ends with `Dialog.Close(answer)` or `Dialog.Dismiss()`. `DialogResult<TResult>` keeps an
answer apart from a dismissal (`IsAnswered`, `TryGetValue`, `GetValueOrDefault`, `Value`).
`ShowCustomAsync` and `Close(object)` were removed. A `<DialogContainer />` has to be
interactive and in the same scope as the code that calls the service. The full guide is
[`src/Vibe.UI/Services/README.md`](../src/Vibe.UI/Services/README.md).

---

## Services and their lifetimes

`services.AddVibeUI()` (`src/Vibe.UI/ServiceCollectionExtensions.cs`) registers:

| Service | Lifetime | Why |
| --- | --- | --- |
| `IDialogService` | scoped | holds what one user's screen shows; on the server a scope is one circuit, and a singleton would show one user's dialog to everyone |
| `IToastService` | scoped | as above |
| `IThemeService`, `VibeThemeOptions` | singleton | configuration only |
| `IPropertyMetadataResolver` and the metadata providers | singleton | caches are concurrent |

A scoped service cannot be injected into a singleton.

---

## Themes

Three built-in themes, Tide (the default), Ink and Dune, each in light and dark. Dark mode is
the `dark` class on the root element; `ThemeToggle` sets it. A team's own theme is a JSON file
in the same format as `themes/*.json`; `vibe init --theme <file>` and
`vibe theme apply <file>` write it into a project's `vibe-base.css`. See [THEMING.md](THEMING.md)
and [themes/README.md](../themes/README.md).

---

## CLI

The `vibe` tool copies component source into a project. Beyond `init`, `add`, `update` and
`css`, two options matter for the patterns above:

- `vibe init --with-fluentvalidation` copies the FluentValidation adapter (`FluentValidator`,
  `AddVibeFluentValidation`) and adds the FluentValidation package reference.
- `vibe update --infrastructure` refreshes the infrastructure `vibe init` copied (the `Vibe/`
  folder, interop scripts, utility CSS) and the FluentValidation adapter if the project has
  it. Components, the components directory and the colors are left alone.

Components are copied into one flat folder (`Components/vibe` by default), whatever category
they have in this repository, so a project needs one `@using` and nobody has to remember
whether `Select` is an input or a form control. `vibe add --output` puts one elsewhere.

The commands are in the [CLI readme](../src/Vibe.UI.CLI/README.cli.md); how the tool works is
in [CLI.md](CLI.md).

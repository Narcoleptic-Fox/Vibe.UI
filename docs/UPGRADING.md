# Upgrading from 1.0.0-alpha1

The beta changes much of the API. This page lists what breaks and what to write instead. The
[changelog](../CHANGELOG.md) also lists what is new.

Your app must target .NET 10 (`net10.0`) first.

## If you reference the packages

Set every Vibe.UI package to the same version, build, and work through the table below.

## If you copied the source with the CLI

The refresh replaces files in `Vibe/`, so commit your work first.

1. Update the tool to the beta: `dotnet tool update -g Vibe.UI.CLI --version <version>`.
2. Run `vibe init` in the project and agree to overwrite. It asks for the components folder, so give
   the one you already use, and for a color. It replaces `Vibe/`, the scripts in `wwwroot/js`, and
   `wwwroot/css/vibe-base.css`, which needs the tokens the new components use.
3. Delete the components listed as removed below from your components folder.
4. Run `vibe update` to replace the components you have not edited. It skips the ones you have, and
   shows how they differ. An alpha component may not compile against the beta's `Vibe/`, so run
   `vibe update <component> --force` for each one it skipped, then carry your changes over from the
   copy it leaves in `.vibe/backups`.
5. Build, and work through the table below.

The alpha put the dialog, theme and toast services one folder too deep, in
`Vibe/Services/Dialog/Dialog` for example. Step 2 moves those copies to `.vibe/backups`. If you
edited them, carry your changes over to the new files.

## What to change

| In the alpha | In the beta |
| --- | --- |
| `<Input Label="Name" />` with nothing bound | State the type: `<Input TValue="string" Label="Name" />` |
| `<Input Variant="InputVariant.Outlined" />` | Remove `Variant` |
| `<ValidatedInput>` | `<PropertyInput For="() => model.Name" />`, or an `Input` inside a `FormField`. Put the rules on the model |
| `<FormField ValidationFor="...">` | `<FormField For="...">`. `ValidationFor` throws and says so |
| `Combobox.ComboboxOption` | `ComboboxOption<TValue>` |
| `<RadioGroupItem Value="free">` | `Value` is now a C# expression: `<RadioGroupItem Value="@("free")">` |
| `<ToggleGroupItem Value="left">` | The same: `<ToggleGroupItem Value="@("left")">` |
| `ToggleGroup.ToggleGroupType` and the other enums nested in `ToggleGroup` and `RadioGroup` | The same names in `Vibe.UI.Enums` |
| `<DataTable>` | `<VibeGrid>` with `<VibeColumn>`, or `Table` for a few fixed rows |
| `<Divider>` | `<Separator>`. It has no label |
| `<Drawer Side="right">` | `<Sheet Side="Sheet.SheetSide.Right">` |
| `<Sonner>` | `IToastService` with a `<ToastContainer />` |
| `<Radio>` | `<RadioGroup>` with `<RadioGroupItem>` |
| `<VirtualScroll>` | Blazor's own `<Virtualize>` |
| `DataTableExporter` | No replacement |
| `Dialogs.ShowCustomAsync(...)` and `Dialogs.Close(result)` | `Dialogs.ShowAsync<TResult>(...)`. The content closes itself through the handle it is given |
| `BaseColor = "Zinc"`, or another alpha color | `"Tide"`, `"Ink"`, `"Dune"` or `"Custom"`. Any other name throws |

A dialog with a typed answer:

```razor
@inject IDialogService Dialogs

@code {
    private async Task Pick()
    {
        DialogResult<int> result = await Dialogs.ShowAsync<int>(
            "Pick a number",
            dialog => @<Button OnClick="() => dialog.Close(3)">Three</Button>);

        if (result.TryGetValue(out var number))
        {
            // answered; otherwise the dialog was dismissed
        }
    }
}
```

## What changes without a build error

- **Forms.** `Form` no longer shows a validation summary, because each message already appears by its
  field. Set `ShowValidationSummary="true"` to bring it back. It also turns off the browser's own
  validation. Set `NativeValidation="true"` to keep it.
- **Prompts.** `ShowPromptAsync` returns `null` for a cancel. It used to return an empty string.
- **Date ranges.** The boxes of `DateRangePicker` take typing, so a click in one no longer opens the
  calendar. The calendar button and the down arrow do. With a `StartDateChanged` or
  `EndDateChanged` handler attached, the picker shows only the dates you pass back to it.
- **Dialogs without a container.** Showing a dialog throws when the page has no
  `<DialogContainer />`. It used to wait forever.
- **Rich text.** `RichTextEditor` shows `Content` as text. To show it as HTML, sanitize it on the
  server and set `RenderTrustedHtml="true"`.
- **Custom themes.** A custom color or `BorderRadius` that is not a CSS color or length throws.
- **Service lifetimes.** `IDialogService` and `IToastService` are scoped. Inject them into components
  or scoped services. A singleton can't take them.
- **Combobox.** The list closes when focus leaves the box, and a search left unfinished goes back to
  the selected option's label. With `AllowFreeText`, the text becomes the value when focus leaves as
  well as on Enter, Enter picks a suggestion only when the arrow keys moved to it or the text is its
  whole label, and emptying the box clears a `string`. Set `Clearable="false"` to prevent that. CSS
  that targets `.combobox-backdrop` does nothing now.
- **Toggle groups.** Pressing the selected item of a single `ToggleGroup` clears it only when the
  bound type can be null.
- **Colors.** The default theme is Tide, which is teal. `vibe-base.css` now also sets the page's
  background and text color.

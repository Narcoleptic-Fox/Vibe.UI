# Theming

*Last checked against the source 2026-12-23.*

Vibe.UI is themed with CSS custom properties named after shadcn/ui's (`--vibe-background`,
`--vibe-primary`, and so on). Components read the tokens and never a literal color, so changing
a token changes every component that uses it.

## Where the colors come from

| You use | The colors are in | Default |
| --- | --- | --- |
| The `Vibe.UI` package | `_content/Vibe.UI/css/vibe-base.css` | Tide |
| Source copied by the CLI | `wwwroot/css/vibe-base.css` in your project, between the `vibe:colors` markers | the base color you chose at `vibe init` |

Which stylesheets to link, and in what order, is in [CSS setup](CSS-SETUP.md).

## Three ways to change them

| Way | Use it when | Works with |
| --- | --- | --- |
| Override tokens in your own stylesheet | you want to change a few colors or the radius | package and CLI |
| A theme file, applied by the CLI | a team keeps one set of brand colors for several apps | CLI |
| `AddVibeUI(options => ...)` with `<ThemeProvider />` | the colors come from configuration or are chosen at run time | package and CLI |

Pick one. A `ThemeProvider` writes its colors over the stylesheet, so with a theme file or
token overrides, leave it out.

### Override tokens

Set the variables in a stylesheet loaded after `vibe-base.css`:

```css
:root {
    --vibe-primary: hsl(220 90% 56%);
    --vibe-primary-foreground: hsl(0 0% 100%);
    --vibe-radius: 0.75rem;
}

.dark {
    --vibe-primary: hsl(220 90% 64%);
}
```

### A theme file

One JSON file holds every token for light and dark. `vibe init --theme brand.json` applies it
to a new project and `vibe theme apply brand.json` to an initialised one. The file is checked
before anything is written, and color pairs under WCAG 2 AA are reported. The format and the
rules are in the [CLI readme](../src/Vibe.UI.CLI/README.cli.md) and
[`themes/README.md`](../themes/README.md).

### Configuration and ThemeProvider

```csharp
// Program.cs
builder.Services.AddVibeUI(options =>
{
    options.BaseColor = "Ink";        // Tide (default), Ink, Dune or Custom
    options.BorderRadius = "0.75rem"; // default 0.5rem
});
```

```razor
@* App.razor or MainLayout.razor *@
<ThemeProvider />
```

`ThemeProvider` renders a `<style>` element with the configured colors, which overrides the
ones in `vibe-base.css`. Without it the options have no effect. You still link `vibe-base.css`
for everything that is not a color.

`BaseColor = "Custom"` starts from Tide and changes only the colors you set:

```csharp
builder.Services.AddVibeUI(options =>
{
    options.BaseColor = "Custom";
    options.LightColors = new CustomThemeColors
    {
        Primary = "hsl(346 77% 50%)",
        Border = "hsl(240 5.9% 90%)"
    };
    options.DarkColors = new CustomThemeColors
    {
        Primary = "hsl(346 77% 65%)"
    };
});
```

Colors that follow another keep following it: text on a surface follows `Foreground`, the hover
fill (`Accent`) follows `Secondary`, and the focus ring and links follow `Primary`. Surfaces do
not follow each other: `Background`, `Card`, `Popover` and `Muted` are four levels of the page,
so set each one you want to change. `CustomThemeColors` has a property for each of the 19
shadcn/ui tokens; the role tokens below cannot be set this way.

The values are written into a `<style>` element, so each has to look like a CSS color or length.
Anything else, such as a value with a semicolon or a brace, throws when the theme is rendered.

Any other `BaseColor` throws with the list of accepted names. The earlier palettes (Slate, Gray,
Zinc, Neutral, Stone, Blue) were removed.

## Dark mode

Dark mode is the `dark` class on the `<html>` element. Every token has a value under `.dark`.

`<ThemeToggle />` is a button that adds and removes the class. It stores the choice in
`localStorage` under `StorageKey` (default `vibe-theme`) and, when nothing is stored, follows
the system preference. `ShowLabel` adds the word beside the icon, and `LightIcon` and
`DarkIcon` replace the icons.

To control it yourself, add or remove the class from your own script:
`document.documentElement.classList.toggle('dark')`.

## Built-in themes

Three themes ship with Vibe.UI. They are its own, not ports of another library's palettes.

| Theme | Character | Primary |
| --- | --- | --- |
| **Tide** (default) | Cool blue-grey surfaces | Deep teal |
| **Ink** | True neutral grey | Near black in light mode, near white in dark |
| **Dune** | Warm sand surfaces | Muted plum |

Light and dark are built differently on purpose. In light mode the page is a mid grey, cards
and popovers are white, sunken areas are a darker grey with a border, and popovers are lifted
by shadow. In dark mode the four levels are four steps of lightness.

Every built-in color is defined once, in [`themes/`](../themes/README.md). The stylesheet's
color block and the palettes the theme service and the CLI use are generated from those files,
and a test fails if a generated file is edited by hand.

## Tokens

The complete list of color tokens, with every value, is
[`themes/tide.json`](../themes/tide.json): a token there named `primary` is `--vibe-primary`
in CSS.

### Surfaces

Each surface token is one level of the page. Components pick the level they sit on, so a theme
can give the levels different colors.

| Level | Token | Used for |
| --- | --- | --- |
| 0 | `--vibe-muted` | Sunken areas: tracks, wells, disabled and read-only fields |
| 1 | `--vibe-background` | The page itself |
| 2 | `--vibe-card` | Cards, panels, fields and buttons that sit on the page |
| 3 | `--vibe-popover` | Anything that floats: menus, toasts, sheets, hover cards |

`--vibe-accent` is the fill for hovered, pressed and highlighted items. A sunken surface that
darkens on hover (a filled input, a scrollbar thumb) still starts from `--vibe-muted`.

### Brand, text and edges

| Token | Job |
| --- | --- |
| `--vibe-foreground` | Main text |
| `--vibe-primary`, `--vibe-secondary` | The main action and the quieter one |
| `--vibe-destructive` | Errors and dangerous actions |
| `--vibe-border` | Dividers and the edges of surfaces |
| `--vibe-input` | The edge of a field or control, held to 3:1 against every surface |
| `--vibe-ring` | The focus ring |
| `--vibe-radius` | Corner radius |

Each fill has a `-foreground` partner for the text on it: `--vibe-primary-foreground`,
`--vibe-secondary-foreground`, `--vibe-muted-foreground`, `--vibe-accent-foreground`,
`--vibe-destructive-foreground`, `--vibe-card-foreground` and `--vibe-popover-foreground`.

### Roles

These tokens name a job a color does. Every built-in theme sets each of them.

| Token | Job |
| --- | --- |
| `--vibe-sunken-border` | Edge of a sunken well |
| `--vibe-link` | Links and inline actions |
| `--vibe-destructive-text`, `--vibe-success-text`, `--vibe-warning-text`, `--vibe-info-text` | A status color used as text or an icon |
| `--vibe-destructive-soft`, `--vibe-success-soft`, `--vibe-warning-soft`, `--vibe-info-soft` | A quiet status background the matching `-text` stays readable on |

If you write your own theme in CSS, set these as well as the surface and brand colors. They
have no fallback: a theme that sets only `--vibe-primary` keeps Tide's link color.

## Troubleshooting

| Symptom | Cause | Fix |
| --- | --- | --- |
| Components have no colors | `vibe-base.css` is not loaded | link it; see [CSS setup](CSS-SETUP.md) |
| `AddVibeUI(options => ...)` changes nothing | there is no `<ThemeProvider />` | add it to the layout |
| Token overrides or a theme file change nothing | a `ThemeProvider` is writing over them, or the overrides load before `vibe-base.css` | remove the `ThemeProvider`; load overrides last |
| Dark mode does nothing | the `dark` class is not on `<html>` | check in the browser's inspector that `ThemeToggle` or your script sets it |
| Links keep Tide's color in your own theme | the role tokens are not set | set `--vibe-link` and the other role tokens |

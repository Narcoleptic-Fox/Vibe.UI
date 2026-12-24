# Vibe.UI CSS setup

*Last checked 2026-12-22, on .NET 10.*

Which stylesheets a Blazor app links to use Vibe.UI, and why. For the scanner, generator,
command line and MSBuild targets, see [Vibe.UI.CSS](VIBE-UI-CSS.md). For colors and dark mode,
see [THEMING.md](THEMING.md).

## The rule

Link Vibe.UI's token and utility stylesheets, then your app's own scoped bundle,
`{YourApp}.styles.css`. Never link `_content/Vibe.UI/Vibe.UI.bundle.scp.css` yourself.

```mermaid
flowchart TD
    A["{YourApp}.styles.css<br/>(linked by the page)"] -->|"@import"| Q["QuickGrid's scoped bundle<br/>(VibeGrid's columns, header cells, options popup)"]
    A -->|"@import"| V["Vibe.UI's scoped bundle<br/>(every component's .razor.css)"]
    A --> O["your own components' .razor.css"]
    style A fill:#1f6f3f,color:#fff
```

The .NET build writes one scoped bundle per app. It `@import`s the bundle of every Razor class
library the app references, Vibe.UI and Microsoft's QuickGrid included, each by its
fingerprinted file name (`Vibe.UI.<hash>.bundle.scp.css`). So:

| What the page links | Result |
| --- | --- |
| `{YourApp}.styles.css` | Vibe.UI's and QuickGrid's scoped styles, each once. **Correct** |
| `_content/Vibe.UI/Vibe.UI.bundle.scp.css` only | No QuickGrid styles. A `VibeGrid` header cell is `position: static`, though QuickGrid positions a column's options popup and resize handle absolutely against it; an unsorted sortable column keeps no room for its sort arrow |
| both | Vibe.UI's scoped styles load twice, under two addresses (the plain name and the fingerprinted one) |

Microsoft documents the same: a library's scoped styles reach the app through the app's
bundle, and the library's bundle is not linked by hand
([CSS isolation, Razor class library support](https://learn.microsoft.com/aspnet/core/blazor/components/css-isolation#razor-class-library-rcl-support)).
The Blazor project templates already link the app's bundle; keep that link.

## Stylesheets

| File | Needed | Holds | Size, raw / gzip |
| --- | --- | --- | --- |
| `_content/Vibe.UI/css/vibe-base.css` | yes | color tokens for light and dark, radii, font sizes, shadows, control heights, keyframes | 11 KB / 3 KB |
| `_content/Vibe.UI/css/vibe-utilities.css` | when you use the prebuilt `vibe-*` utility classes or the spacing tokens | spacing scale, utilities | 13 KB / 2.5 KB |
| `_content/Vibe.UI/css/vibe-preflight.css` | opt-in | a Tailwind-style reset of native elements across the whole page | 2.4 KB / 1.1 KB |
| `{YourApp}.styles.css` | yes | imports Vibe.UI's scoped bundle (368 KB / 50 KB) and QuickGrid's (8.6 KB / 2.5 KB), plus your own scoped CSS | |

Sizes are from a Release publish of the docs site on the date above. If you generate utilities
with Vibe.UI.CSS, link its output (for example `css/Vibe.UI.CSS`) in place of
`vibe-utilities.css`.

## Standalone Blazor WebAssembly

`wwwroot/index.html`, with `MyApp` your project's assembly name:

```html
<head>
    <base href="/" />
    <link rel="stylesheet" href="_content/Vibe.UI/css/vibe-base.css" />
    <link rel="stylesheet" href="_content/Vibe.UI/css/vibe-utilities.css" />
    <link rel="stylesheet" href="MyApp.styles.css" />
    <link rel="stylesheet" href="css/app.css" />
</head>
```

The address is relative, so it follows `<base href>` when the app is served under a path
such as `/MyApp/`, and the bundle's `@import`s resolve against the bundle itself.

## Blazor Web App (static SSR, Interactive Server, WebAssembly or Auto)

`Components/App.razor` in the server project:

```razor
<head>
    <base href="/" />
    <link rel="stylesheet" href="_content/Vibe.UI/css/vibe-base.css" />
    <link rel="stylesheet" href="_content/Vibe.UI/css/vibe-utilities.css" />
    <link rel="stylesheet" href="@Assets["app.css"]" />
    <link rel="stylesheet" href="@Assets["MyApp.styles.css"]" />
    <ImportMap />
    <HeadOutlet />
</head>
```

`MyApp` is the server project's assembly name. Link only the server project's bundle: it
carries the libraries' bundles for every render mode, and a client project in the same solution
needs no link of its own. Do not add a link to Vibe.UI's bundle beside it.

Safari may log a 404 for `/<page path>/_content/Vibe.UI/Vibe.UI.<hash>.bundle.scp.css` on
pages below the root. It comes from a preload header the SDK sends, nothing is missing, and the
styles still load: see [Compatibility](Compatibility.md#a-404-in-safaris-console-on-pages-below-the-root).

## Components installed with the CLI

`vibe add` copies a component's `.razor` and `.razor.css` into your project, so its scoped
styles are part of your app's own bundle; link `{YourApp}.styles.css` as above. `vibe init`
copies `vibe-base.css` and `vibe-utilities.css` into `wwwroot/css/` and prints the links to add
for your project's layout. A copied `VibeGrid` brings the QuickGrid package with it, and the
app's bundle imports QuickGrid's styles the same way.

## Order

1. `vibe-preflight.css`, if you use it
2. `vibe-base.css`
3. `vibe-utilities.css` or the generated utilities
4. `{YourApp}.styles.css` and your own stylesheets
5. Your theme overrides last, so they win over the tokens

## Overriding tokens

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

The token names, the three built-in themes and how to write a theme file for the CLI are in
[THEMING.md](THEMING.md). Dark mode is the `dark` class on the root element; `<ThemeToggle />`
sets it.

## Troubleshooting

| Symptom | Cause | Fix |
| --- | --- | --- |
| Components have no colors, radii or heights | `vibe-base.css` is not loaded | link it before the other Vibe stylesheets |
| Components are unstyled boxes | the app's scoped bundle is not loaded | link `{YourApp}.styles.css`; check the browser's network tab for a 404 on it |
| `VibeGrid` header cells are `position: static` (QuickGrid makes them `relative`) | the page links Vibe.UI's bundle in place of the app's | replace that link with `{YourApp}.styles.css` |
| The network tab shows two `Vibe.UI*.bundle.scp.css` files | the page links Vibe.UI's bundle beside the app's | remove the link to Vibe.UI's bundle |
| Token overrides do nothing | the overrides load before `vibe-base.css` | load them after it |

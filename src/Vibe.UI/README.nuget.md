# Vibe.UI

Blazor component library, inspired by shadcn/ui: typed inputs and forms, a data grid on
Microsoft's QuickGrid, overlays, navigation and theming.

Requires the .NET 10 SDK. This is a beta release; APIs may change before stable
1.0.

## Installation

```bash
dotnet add package Vibe.UI --version 1.0.0-beta
```

## Setup

### 1. Add Base CSS

Add to your `App.razor`, `_Host.cshtml`, or `index.html`:

```html
<head>
    <!-- Design tokens, themes, reset -->
    <link href="_content/Vibe.UI/css/vibe-base.css" rel="stylesheet" />

    <!-- Your app's scoped bundle: it imports Vibe.UI's and QuickGrid's (required) -->
    <link href="MyApp.styles.css" rel="stylesheet" />
</head>
```

`MyApp` is your project's assembly name; in a Blazor Web App write it as
`@Assets["MyApp.styles.css"]`. The Blazor templates already link it. Do not link
`_content/Vibe.UI/Vibe.UI.bundle.scp.css` yourself: that leaves out QuickGrid's styles, and
beside the app's bundle it loads Vibe.UI's twice.

**Optional:** Add utility classes:

```html
<link href="_content/Vibe.UI/css/vibe-utilities.css" rel="stylesheet" />
```

### 2. Register services

```csharp
// Program.cs
using Vibe.UI;

builder.Services.AddVibeUI();
```

### 3. Use components

```razor
@using Vibe.UI.Components
@using Vibe.UI.Enums

<Button Variant="ButtonVariant.Primary">Click me</Button>
<Input Label="Name" @bind-Value="name" />
<Card>
  <h3>Card Title</h3>
  <p>Card content</p>
</Card>
```

## Alternative: CLI Approach (Recommended)

For full source code control, use the CLI instead:

```bash
dotnet tool install -g Vibe.UI.CLI --version 1.0.0-beta
vibe init
vibe add button
```

### CLI Benefits:
- Own the source code
- Customize any component
- No Vibe.UI package dependency

### Package Benefits:
- Quick setup
- Automatic updates
- Smaller project size

Choose the approach that fits your needs!

## Chart.js Setup (Optional)

If using the `Chart` component, add Chart.js:

```html
<head>
    <script src="https://cdn.jsdelivr.net/npm/chart.js@4.5.1/dist/chart.umd.min.js"></script>
    <script src="_content/Vibe.UI/js/vibe-chart.js"></script>
</head>
```

## Features

- Every component has its own unit tests
- Built-in theming system (light/dark mode)
- Chart.js integration
- Labels, required markers and limits read from DataAnnotations or a C# profile; add
  `Vibe.UI.FluentValidation` to read them from FluentValidation validators
- ARIA and keyboard support across core interactive components
- Responsive design
- Minimal dependencies

Automated accessibility gates do not constitute formal WCAG certification. See
the full accessibility and beta-readiness documentation for the manual evidence
still required.

## Documentation

Full documentation: https://narcoleptic-fox.github.io/Vibe.UI/

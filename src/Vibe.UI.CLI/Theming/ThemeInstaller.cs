using System.Globalization;
using Spectre.Console;
using Vibe.UI.Services.Theme;

namespace Vibe.UI.CLI.Theming;

/// <summary>
/// Applies a theme to a project's <c>vibe-base.css</c>: a built-in one chosen by name in
/// <c>vibe init</c>, or a team's own file in <c>vibe init --theme</c> and
/// <c>vibe theme apply</c>. Every path goes through <see cref="ThemeStylesheet.Render"/>, so a
/// built-in theme's own file gives the same stylesheet as choosing it by name.
/// </summary>
public static class ThemeInstaller
{
    public const string StylesheetRelativePath = "wwwroot/css/vibe-base.css";

    /// <summary>A built-in theme, from the table generated from <c>themes/*.json</c>.</summary>
    public static ThemeDefinition BuiltIn(string name)
    {
        var light = ThemePaletteData.Find(name, dark: false);
        var dark = ThemePaletteData.Find(name, dark: true);
        if (light is null || dark is null)
        {
            throw new ThemeException(
                $"Unknown base color: {name}. Use one of {string.Join(", ", ThemePaletteData.Names)}."
            );
        }

        return new ThemeDefinition(name, name == ThemePaletteData.Default, light, dark);
    }

    /// <summary>
    /// Reads and validates a theme file. Everything a theme file can be refused for is refused
    /// here, before any file is written.
    /// </summary>
    public static ThemeDefinition LoadFile(string path)
    {
        var theme = ThemeFile.Load(path);
        var required = BuiltIn(ThemePaletteData.Default);
        ThemeFile.RequireTokens(
            theme,
            path,
            required.Light.Select(token => token.Key).ToArray(),
            required.Dark.Select(token => token.Key).ToArray()
        );
        return theme;
    }

    /// <summary>
    /// The stylesheet with the theme written in, or a <see cref="ThemeException"/> when there is
    /// no stylesheet or nowhere in it to write. Nothing is written.
    /// </summary>
    public static string Render(string stylesheetPath, ThemeDefinition theme)
    {
        if (!File.Exists(stylesheetPath))
        {
            throw new ThemeException(
                $"{stylesheetPath} does not exist. Run vibe init first, or restore the stylesheet."
            );
        }

        return ThemeStylesheet.Render(File.ReadAllText(stylesheetPath), theme, stylesheetPath);
    }

    public static async Task ApplyAsync(string stylesheetPath, ThemeDefinition theme)
    {
        var rendered = Render(stylesheetPath, theme);
        await File.WriteAllTextAsync(stylesheetPath, rendered);
    }

    /// <summary>
    /// Prints each token pair under WCAG 2 AA. A warning only: a brand's colors are its own, so
    /// the theme is applied either way.
    /// </summary>
    public static void ReportContrast(ThemeDefinition theme, IAnsiConsole console)
    {
        var shortfalls = WcagContrast.Shortfalls(theme);
        if (shortfalls.Count == 0)
        {
            return;
        }

        console.MarkupLine(
            $"[yellow]Warning:[/] {shortfalls.Count} token pair(s) in {Markup.Escape(theme.Name)} are under WCAG 2 AA contrast. The theme is applied anyway."
        );
        foreach (var shortfall in shortfalls)
        {
            console.WriteLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"  {shortfall.Mode}: --vibe-{shortfall.Pair.Foreground} on --vibe-{shortfall.Pair.Background} is {shortfall.Ratio:0.00}:1, needs {shortfall.Pair.Minimum:0.0}:1"
                )
            );
        }
    }
}

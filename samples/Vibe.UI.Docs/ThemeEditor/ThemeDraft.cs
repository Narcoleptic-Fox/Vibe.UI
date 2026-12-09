using Vibe.UI.CLI.Theming;
using Vibe.UI.Services.Theme;

namespace Vibe.UI.Docs.ThemeEditor;

/// <summary>
/// A theme being edited on the theme editor page: a copy of a built-in theme, token for token,
/// whose values the reader changes. Tokens keep the built-in theme's order, which is the order the
/// file is written in, so every token the CLI requires is always present.
/// </summary>
public sealed class ThemeDraft
{
    private readonly KeyValuePair<string, string>[] light;
    private readonly KeyValuePair<string, string>[] dark;

    private ThemeDraft(
        string baseTheme,
        KeyValuePair<string, string>[] light,
        KeyValuePair<string, string>[] dark
    )
    {
        BaseTheme = baseTheme;
        this.light = light;
        this.dark = dark;
    }

    /// <summary>The built-in themes a draft can start from, from the table the CLI also reads.</summary>
    public static IReadOnlyList<string> BuiltInNames => ThemePaletteData.Names;

    public static string DefaultBuiltIn => ThemePaletteData.Default;

    /// <summary>The built-in theme this draft started from.</summary>
    public string BaseTheme { get; }

    public static ThemeDraft FromBuiltIn(string name)
    {
        var light = ThemePaletteData.Find(name, dark: false);
        var dark = ThemePaletteData.Find(name, dark: true);
        if (light is null || dark is null)
        {
            throw new ArgumentException($"{name} is not a built-in theme.", nameof(name));
        }

        // Copies, so editing the draft never touches the shared table.
        return new ThemeDraft(name, [.. light], [.. dark]);
    }

    public IReadOnlyList<KeyValuePair<string, string>> Tokens(bool darkMode) =>
        darkMode ? dark : light;

    /// <summary>
    /// Sets a token to a value the CLI accepts. Anything else is refused here, so the draft, and so
    /// the downloaded file, never holds a value the CLI would refuse.
    /// </summary>
    public void Set(bool darkMode, string token, string hsl)
    {
        if (HslColor.TryToRgb(hsl) is null)
        {
            throw new ArgumentException($"{hsl} is not an hsl(H S% L%) color.", nameof(hsl));
        }

        var tokens = darkMode ? dark : light;
        var index = Array.FindIndex(tokens, pair => pair.Key == token);
        if (index < 0)
        {
            throw new ArgumentException($"{token} is not a token of this theme.", nameof(token));
        }

        tokens[index] = new KeyValuePair<string, string>(token, hsl);
    }

    /// <summary>The draft as the CLI's own theme type, under <paramref name="name"/>.</summary>
    public ThemeDefinition ToDefinition(string name) => new(name, false, [.. light], [.. dark]);
}

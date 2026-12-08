namespace Vibe.UI.CLI.Theming;

/// <summary>A foreground token, the background it sits on, and the WCAG 2 AA ratio it needs.</summary>
public sealed record ContrastPair(string Foreground, string Background, double Minimum);

/// <summary>A pair in one mode that falls short of its minimum.</summary>
public sealed record ContrastShortfall(string Mode, ContrastPair Pair, double Ratio);

/// <summary>
/// WCAG 2 contrast, and the token pairs it is measured on. The library's contrast tests gate
/// the built-in themes on these pairs, and <c>vibe</c> reports them for a theme file: one list,
/// one formula.
/// </summary>
public static class WcagContrast
{
    /// <summary>Text, SC 1.4.3.</summary>
    public const double Text = 4.5;

    /// <summary>Boundaries that identify a control, and the focus indicator, SC 1.4.11.</summary>
    public const double NonText = 3.0;

    public static IReadOnlyList<ContrastPair> Pairs { get; } =
    [
        new("foreground", "background", Text),
        new("card-foreground", "card", Text),
        new("popover-foreground", "popover", Text),
        new("primary-foreground", "primary", Text),
        new("secondary-foreground", "secondary", Text),
        new("accent-foreground", "accent", Text),
        // A hovered row keeps its own text colors on the hover fill.
        new("foreground", "accent", Text),
        new("muted-foreground", "accent", Text),
        new("foreground", "muted", Text),
        new("muted-foreground", "background", Text),
        new("muted-foreground", "card", Text),
        new("muted-foreground", "popover", Text),
        new("muted-foreground", "muted", Text),
        new("sidebar-foreground", "sidebar-background", Text),
        // Status colors are used as a fill under their -foreground...
        new("destructive-foreground", "destructive", Text),
        new("success-foreground", "success", Text),
        new("warning-foreground", "warning", Text),
        new("info-foreground", "info", Text),
        // ...and as a mark with no text on it (a progress bar, a status dot), on the page or a card.
        new("destructive", "background", NonText),
        new("destructive", "card", NonText),
        new("success", "background", NonText),
        new("success", "card", NonText),
        new("warning", "background", NonText),
        new("warning", "card", NonText),
        new("info", "background", NonText),
        new("info", "card", NonText),
        // Status text and icons use the -text role, on every surface text can sit on.
        new("destructive-text", "background", Text),
        new("destructive-text", "card", Text),
        new("destructive-text", "muted", Text),
        new("destructive-text", "popover", Text),
        new("success-text", "background", Text),
        new("success-text", "card", Text),
        new("success-text", "muted", Text),
        new("success-text", "popover", Text),
        new("warning-text", "background", Text),
        new("warning-text", "card", Text),
        new("warning-text", "muted", Text),
        new("warning-text", "popover", Text),
        new("info-text", "background", Text),
        new("info-text", "card", Text),
        new("info-text", "muted", Text),
        new("info-text", "popover", Text),
        // ...and on its own soft tint.
        new("destructive-text", "destructive-soft", Text),
        new("success-text", "success-soft", Text),
        new("warning-text", "warning-soft", Text),
        new("info-text", "info-soft", Text),
        // Links and inline actions.
        new("link", "background", Text),
        new("link", "card", Text),
        new("link", "popover", Text),
        new("link", "muted", Text),
        // Control boundaries and the focus indicator.
        new("input", "background", NonText),
        new("input", "card", NonText),
        new("input", "muted", NonText),
        new("ring", "background", NonText),
        new("primary", "background", NonText),
    ];

    /// <summary>The WCAG 2 contrast ratio of two <c>hsl()</c> colors, from 1 to 21.</summary>
    public static double Ratio(string first, string second) =>
        Ratio(Luminance(Rgb(first)), Luminance(Rgb(second)));

    /// <summary>Every pair under its minimum, in both modes, in pair order.</summary>
    public static IReadOnlyList<ContrastShortfall> Shortfalls(ThemeDefinition theme)
    {
        var shortfalls = new List<ContrastShortfall>();
        foreach (var (mode, tokens) in new[] { ("light", theme.Light), ("dark", theme.Dark) })
        {
            var values = tokens.ToDictionary(token => token.Key, token => token.Value);
            foreach (var pair in Pairs)
            {
                var ratio = Ratio(values[pair.Foreground], values[pair.Background]);
                if (ratio < pair.Minimum)
                {
                    shortfalls.Add(new ContrastShortfall(mode, pair, ratio));
                }
            }
        }

        return shortfalls;
    }

    private static double Ratio(double first, double second) =>
        (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);

    private static double Luminance(double[] rgb) =>
        (0.2126 * Linear(rgb[0])) + (0.7152 * Linear(rgb[1])) + (0.0722 * Linear(rgb[2]));

    private static double[] Rgb(string value) =>
        HslColor.TryToRgb(value)
        ?? throw new FormatException($"'{value}' is not an hsl(H S% L%) color.");

    private static double Linear(double channel) =>
        channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
}

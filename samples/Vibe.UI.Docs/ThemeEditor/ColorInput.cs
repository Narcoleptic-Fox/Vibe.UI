using System.Globalization;
using System.Text.RegularExpressions;
using Vibe.UI.CLI.Theming;

namespace Vibe.UI.Docs.ThemeEditor;

/// <summary>
/// What a reader types or picks for a token, turned into the <c>hsl(H S% L%)</c> value a theme file
/// holds. The CLI reads only hsl; people think in hex. Converting hex to hsl is the one direction
/// the CLI never needs, so it lives here. Every result is checked with the CLI's own
/// <see cref="HslColor"/>, so the grammar it accepts is defined once.
/// </summary>
public static partial class ColorInput
{
    /// <summary>
    /// The hsl value for <paramref name="input"/>: a hex color (<c>#rgb</c> or <c>#rrggbb</c>) or an
    /// hsl value the CLI accepts. Null, with a reason, for anything else.
    /// </summary>
    public static string? TryToHsl(string? input, out string? error)
    {
        var text = input?.Trim() ?? string.Empty;
        error = null;

        if (text.Length == 0)
        {
            error = "Enter a color, such as #1f6f3f or hsl(145 56% 28%).";
            return null;
        }

        var hex = Hex().Match(text);
        if (hex.Success)
        {
            var digits = hex.Groups["digits"].Value;
            if (digits.Length == 3)
            {
                digits = string.Concat(digits.Select(digit => new string(digit, 2)));
            }

            var hsl = FromRgb(
                int.Parse(digits[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                int.Parse(digits[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                int.Parse(digits[4..], NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            );
            return Accepted(hsl, text, out error);
        }

        return Accepted(text, text, out error);
    }

    /// <summary>The <c>#rrggbb</c> a color picker shows for an hsl value, or null when it is not one.</summary>
    public static string? ToHex(string hsl)
    {
        var rgb = HslColor.TryToRgb(hsl);
        if (rgb is null)
        {
            return null;
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"#{Byte(rgb[0]):x2}{Byte(rgb[1]):x2}{Byte(rgb[2]):x2}"
        );
    }

    private static string? Accepted(string hsl, string typed, out string? error)
    {
        if (HslColor.TryToRgb(hsl) is null)
        {
            error =
                $"{typed} is not a color. Use hex, such as #1f6f3f, or hsl(H S% L%) with H up to 360 and S and L up to 100%.";
            return null;
        }

        error = null;
        return hsl;
    }

    private static int Byte(double channel) => (int)Math.Round(Math.Clamp(channel, 0, 1) * 255);

    /// <summary>sRGB to hsl, rounded to a tenth, written the way the theme files are.</summary>
    private static string FromRgb(int red, int green, int blue)
    {
        var r = red / 255.0;
        var g = green / 255.0;
        var b = blue / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var lightness = (max + min) / 2;
        var chroma = max - min;

        double hue = 0;
        double saturation = 0;
        if (chroma > 0)
        {
            saturation = chroma / (1 - Math.Abs((2 * lightness) - 1));
            hue =
                max == r ? 60 * (((g - b) / chroma) % 6)
                : max == g ? 60 * (((b - r) / chroma) + 2)
                : 60 * (((r - g) / chroma) + 4);
        }

        var h = Round(hue < 0 ? hue + 360 : hue);
        return $"hsl({Format(h >= 360 ? 0 : h)} {Format(Round(saturation * 100))}% {Format(Round(lightness * 100))}%)";
    }

    private static double Round(double value) =>
        Math.Round(value, 1, MidpointRounding.AwayFromZero);

    private static string Format(double value) =>
        value.ToString("0.#", CultureInfo.InvariantCulture);

    [GeneratedRegex("^#(?<digits>[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$")]
    private static partial Regex Hex();
}

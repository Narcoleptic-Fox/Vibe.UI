using System.Globalization;
using System.Text.RegularExpressions;

namespace Vibe.UI.CLI.Theming;

/// <summary>
/// The one color syntax a theme accepts, <c>hsl(H S% L%)</c>, read the same way when a theme
/// file is validated and when its contrast is measured: a value that passes validation can
/// always be measured.
/// </summary>
public static partial class HslColor
{
    /// <summary>The sRGB channels, 0 to 1, of an <c>hsl(H S% L%)</c> value, or null.</summary>
    public static double[]? TryToRgb(string value)
    {
        var match = Syntax().Match(value);
        if (!match.Success)
        {
            return null;
        }

        var hue = Parse(match.Groups["h"].Value);
        var saturation = Parse(match.Groups["s"].Value);
        var lightness = Parse(match.Groups["l"].Value);
        if (hue > 360 || saturation > 100 || lightness > 100)
        {
            return null;
        }

        return ToRgb(hue / 360.0, saturation / 100.0, lightness / 100.0);
    }

    private static double[] ToRgb(double hue, double saturation, double lightness)
    {
        var q =
            lightness < 0.5
                ? lightness * (1 + saturation)
                : lightness + saturation - (lightness * saturation);
        var p = (2 * lightness) - q;

        return [Channel(p, q, hue + (1.0 / 3)), Channel(p, q, hue), Channel(p, q, hue - (1.0 / 3))];
    }

    private static double Channel(double p, double q, double t)
    {
        t =
            t < 0 ? t + 1
            : t > 1 ? t - 1
            : t;

        return t switch
        {
            < 1.0 / 6 => p + ((q - p) * 6 * t),
            < 1.0 / 2 => q,
            < 2.0 / 3 => p + ((q - p) * ((2.0 / 3) - t) * 6),
            _ => p,
        };
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^hsl\(\s*(?<h>\d+(\.\d+)?)\s+(?<s>\d+(\.\d+)?)%\s+(?<l>\d+(\.\d+)?)%\s*\)$")]
    private static partial Regex Syntax();
}

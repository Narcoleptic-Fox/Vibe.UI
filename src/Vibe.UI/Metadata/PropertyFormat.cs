namespace Vibe.UI.Metadata;

/// <summary>
/// Turns a value into display text with a <see cref="PropertyMetadata.Format"/>. The only place a
/// metadata format is applied, so that every component that shows a value shows it the same way.
/// </summary>
public static class PropertyFormat
{
    /// <summary>
    /// Formats <paramref name="value"/>. The format is in either of the two shapes a source can
    /// give it: a plain format string such as <c>C0</c>, as a profile writes it, or a composite
    /// one such as <c>{0:C0} each</c>, as <c>[DisplayFormat]</c> writes it. Text around the
    /// placeholder in a composite format is kept.
    /// </summary>
    /// <param name="format">The format, or null or empty for none.</param>
    /// <param name="value">The value. Null gives null: there is nothing to show.</param>
    /// <param name="provider">The culture to format in, or null for the current one.</param>
    /// <returns>The display text, or null when <paramref name="value"/> is null.</returns>
    /// <remarks>
    /// A plain format is ignored for a value that cannot take one, such as a string. A composite
    /// format that is not well formed throws <see cref="FormatException"/>, as
    /// <see cref="string.Format(IFormatProvider?, string, object?)"/> does.
    /// </remarks>
    public static string? Apply(string? format, object? value, IFormatProvider? provider = null)
    {
        if (value is null)
        {
            return null;
        }

        if (string.IsNullOrEmpty(format))
        {
            return value.ToString();
        }

        if (IsComposite(format))
        {
            return string.Format(provider, format, value);
        }

        return value is IFormattable formattable
            ? formattable.ToString(format, provider)
            : value.ToString();
    }

    /// <summary>Whether <paramref name="format"/> has a placeholder for the value, so is a composite format.</summary>
    /// <param name="format">The format to look at.</param>
    public static bool IsComposite(string format)
    {
        ArgumentNullException.ThrowIfNull(format);
        return format.Contains("{0", StringComparison.Ordinal);
    }
}

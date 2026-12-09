using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vibe.UI.CLI.Theming;

/// <summary>A theme that cannot be read or applied. Nothing has been written when it is thrown.</summary>
public sealed class ThemeException(string message) : Exception(message);

/// <summary>
/// One theme in the <c>themes/*.json</c> format: a name, then <c>light</c> and <c>dark</c>, each
/// mapping a token name (the part after <c>--vibe-</c>) to an <c>hsl(H S% L%)</c> value, in the
/// order they are written.
/// </summary>
public sealed record ThemeDefinition(
    string Name,
    bool IsDefault,
    IReadOnlyList<KeyValuePair<string, string>> Light,
    IReadOnlyList<KeyValuePair<string, string>> Dark
);

/// <summary>
/// Reads the theme format. The built-in themes are read with it when the library's files are
/// generated, and <c>vibe</c> reads a team's own theme file with it, so there is one reader.
/// </summary>
public static partial class ThemeFile
{
    public static ThemeDefinition Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new ThemeException($"Theme file not found: {path}");
        }

        return Parse(File.ReadAllText(path), path);
    }

    /// <summary>Reads a theme, refusing anything that is not the format. <paramref name="source"/> names it in messages.</summary>
    public static ThemeDefinition Parse(string json, string source)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            throw new ThemeException($"{source} is not valid JSON: {exception.Message}");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new ThemeException(
                    $"{source} must be a JSON object with \"name\", \"light\" and \"dark\"."
                );
            }

            if (
                !root.TryGetProperty("name", out var name)
                || name.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(name.GetString())
            )
            {
                throw new ThemeException($"{source} has no \"name\".");
            }

            var isDefault =
                root.TryGetProperty("default", out var marked)
                && marked.ValueKind == JsonValueKind.True;

            return new ThemeDefinition(
                name.GetString()!,
                isDefault,
                Tokens(root, "light", source),
                Tokens(root, "dark", source)
            );
        }
    }

    /// <summary>
    /// Refuses a theme that leaves out a token in <paramref name="required"/>. A theme written for
    /// an older version is refused here rather than silently losing the tokens added since.
    /// </summary>
    public static void RequireTokens(
        ThemeDefinition theme,
        string source,
        IReadOnlyList<string> requiredLight,
        IReadOnlyList<string> requiredDark
    )
    {
        foreach (
            var (mode, tokens, required) in new[]
            {
                ("light", theme.Light, requiredLight),
                ("dark", theme.Dark, requiredDark),
            }
        )
        {
            var defined = tokens.Select(token => token.Key).ToHashSet(StringComparer.Ordinal);
            var missing = required.FirstOrDefault(token => !defined.Contains(token));
            if (missing is not null)
            {
                throw new ThemeException(
                    $"{source}: \"{mode}\" has no \"{missing}\". Every built-in theme defines it."
                );
            }
        }
    }

    private static KeyValuePair<string, string>[] Tokens(
        JsonElement root,
        string mode,
        string source
    )
    {
        if (!root.TryGetProperty(mode, out var tokens) || tokens.ValueKind != JsonValueKind.Object)
        {
            throw new ThemeException($"{source} has no \"{mode}\" object.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<KeyValuePair<string, string>>();

        // JsonDocument keeps properties in file order, which is the order tokens are written in.
        foreach (var token in tokens.EnumerateObject())
        {
            if (!TokenName().IsMatch(token.Name))
            {
                throw new ThemeException(
                    $"{source}: \"{token.Name}\" in \"{mode}\" is not a token name (lowercase letters, digits and hyphens)."
                );
            }

            if (!seen.Add(token.Name))
            {
                throw new ThemeException(
                    $"{source}: \"{token.Name}\" appears twice in \"{mode}\"."
                );
            }

            var value =
                token.Value.ValueKind == JsonValueKind.String ? token.Value.GetString()! : null;
            if (value is null || HslColor.TryToRgb(value) is null)
            {
                throw new ThemeException(
                    $"{source}: \"{token.Name}\" in \"{mode}\" is {token.Value.GetRawText()}, which is not an hsl(H S% L%) color."
                );
            }

            result.Add(new KeyValuePair<string, string>(token.Name, value));
        }

        return result.ToArray();
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex TokenName();
}

using System.Text;
using System.Text.Json;
using Vibe.UI.CLI.Theming;

namespace Vibe.UI.Docs.ThemeEditor;

/// <summary>What the theme editor page hands the reader: the theme file, and the two CSS color blocks.</summary>
public static class ThemeExport
{
    // The two color blocks of vibe-base.css with nothing between their markers. The CLI's own
    // stylesheet writer fills them, so the copied CSS is the lines vibe theme apply would write.
    private const string EmptyColorBlocks =
        ":root {\n"
        + "  /* vibe:colors:light:start */\n"
        + "  /* vibe:colors:light:end */\n"
        + "}\n"
        + "\n"
        + ".dark {\n"
        + "  /* vibe:colors:dark:start */\n"
        + "  /* vibe:colors:dark:end */\n"
        + "}\n";

    /// <summary>
    /// The theme in the <c>themes/*.json</c> format: <c>name</c>, then <c>light</c> and <c>dark</c>,
    /// tokens in order. Written with <see cref="Utf8JsonWriter"/>, which needs no reflection and so
    /// survives the trimmed docs build. The CLI has a reader for this format and no writer.
    /// </summary>
    public static string ThemeJson(ThemeDefinition theme)
    {
        using var buffer = new MemoryStream();
        using (
            var writer = new Utf8JsonWriter(
                buffer,
                new JsonWriterOptions { Indented = true, NewLine = "\n" }
            )
        )
        {
            writer.WriteStartObject();
            writer.WriteString("name", theme.Name);
            WriteTokens(writer, "light", theme.Light);
            WriteTokens(writer, "dark", theme.Dark);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray()) + "\n";
    }

    /// <summary>The <c>:root</c> and <c>.dark</c> color blocks, for a project that does not use the CLI.</summary>
    public static string ColorBlocks(ThemeDefinition theme) =>
        ThemeStylesheet.Render(EmptyColorBlocks, theme, "the copied CSS");

    /// <summary>A file name for the theme: its name in lowercase, words joined by hyphens.</summary>
    public static string FileName(string themeName)
    {
        var words = new StringBuilder();
        foreach (var character in themeName.Trim().ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                words.Append(character);
            }
            else if (words.Length > 0 && words[^1] != '-')
            {
                words.Append('-');
            }
        }

        var name = words.ToString().Trim('-');
        return (name.Length == 0 ? "theme" : name) + ".json";
    }

    private static void WriteTokens(
        Utf8JsonWriter writer,
        string mode,
        IReadOnlyList<KeyValuePair<string, string>> tokens
    )
    {
        writer.WriteStartObject(mode);
        foreach (var (token, value) in tokens)
        {
            writer.WriteString(token, value);
        }

        writer.WriteEndObject();
    }
}

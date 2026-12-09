using System.Text.RegularExpressions;
using Vibe.UI.CLI.Theming;
using Vibe.UI.Configuration;
using Vibe.UI.Services.Theme;

namespace Vibe.UI.Tests.Theme;

/// <summary>
/// Gates the color tokens on WCAG 2 AA contrast. Text pairs need 4.5:1 (SC 1.4.3) and the
/// boundaries that identify a control need 3:1 (SC 1.4.11). The values are read from the
/// shipped stylesheet and from the theme service output, so a token edited in either place
/// is measured here.
/// </summary>
public partial class TokenContrastTests
{
    // Every theme under themes/, read from the definitions: a theme added there is
    // measured here without being listed anywhere else.
    private static readonly string[] BaseColors =
        ThemeArtifacts.LoadPalettes().Select(palette => palette.Name).ToArray();

    public static IEnumerable<object[]> Cases()
    {
        var sources = new List<string> { "vibe-base.css" };
        sources.AddRange(BaseColors.Select(color => $"ThemeService:{color}"));

        foreach (var source in sources)
        {
            foreach (var theme in new[] { "light", "dark" })
            {
                foreach (var pair in WcagContrast.Pairs)
                {
                    yield return [source, theme, pair.Foreground, pair.Background, pair.Minimum];
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TokenPairMeetsWcag2Contrast(
        string source,
        string theme,
        string foreground,
        string background,
        double minimum
    )
    {
        var tokens = LoadTokens(source, theme);

        tokens.ShouldContainKey(
            foreground,
            $"{source} ({theme}) does not define --vibe-{foreground}"
        );
        tokens.ShouldContainKey(
            background,
            $"{source} ({theme}) does not define --vibe-{background}"
        );

        var ratio = WcagContrast.Ratio(tokens[foreground], tokens[background]);

        ratio.ShouldBeGreaterThanOrEqualTo(
            minimum,
            $"{source} ({theme}): --vibe-{foreground} {tokens[foreground]} on --vibe-{background} "
                + $"{tokens[background]} is {ratio:0.00}:1, needs {minimum:0.0}:1"
        );
    }

    [Fact]
    public void ContrastRatioMatchesTheWcagReferenceValues()
    {
        // Guards the measuring code itself: black on white is 21:1 by definition, and
        // #767676 on white is the well-known 4.54:1 boundary grey.
        WcagContrast.Ratio("hsl(0 0% 0%)", "hsl(0 0% 100%)").ShouldBe(21.0, 0.01);
        WcagContrast.Ratio("hsl(0 0% 46.3%)", "hsl(0 0% 100%)").ShouldBe(4.54, 0.03);
        WcagContrast.Ratio("hsl(0 100% 50%)", "hsl(0 0% 100%)").ShouldBe(4.0, 0.01);
    }

    private static Dictionary<string, string> LoadTokens(string source, string theme)
    {
        // The theme service's output is loaded after vibe-base.css and overrides it, so its
        // tokens are measured on top of the base values, as a browser would resolve them.
        var tokens = ReadTheme(File.ReadAllText(BaseCssPath()), theme);

        if (source.StartsWith("ThemeService:", StringComparison.Ordinal))
        {
            var service = new ThemeService(
                new VibeThemeOptions { BaseColor = source["ThemeService:".Length..] }
            );
            foreach (var (name, value) in ReadTheme(service.GenerateThemeCss(), theme))
            {
                tokens[name] = value;
            }
        }

        return tokens;
    }

    private static Dictionary<string, string> ReadTheme(string css, string theme)
    {
        var tokens = ReadBlock(css, ":root");

        if (theme == "dark")
        {
            foreach (var (name, value) in ReadBlock(css, ".dark"))
            {
                tokens[name] = value;
            }
        }

        return tokens;
    }

    private static Dictionary<string, string> ReadBlock(string css, string selector)
    {
        var match = Regex.Match(
            css,
            $@"(?m)^{Regex.Escape(selector)}\s*\{{(?<body>.*?)^\}}",
            RegexOptions.Singleline
        );
        match.Success.ShouldBeTrue($"No '{selector}' block found");

        return ColorToken()
            .Matches(match.Groups["body"].Value)
            .ToDictionary(
                token => token.Groups["name"].Value,
                token => token.Groups["value"].Value
            );
    }

    private static string BaseCssPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Vibe.slnx")))
        {
            directory = directory.Parent;
        }

        directory.ShouldNotBeNull($"Could not find Vibe.slnx above '{AppContext.BaseDirectory}'");
        return Path.Combine(
            directory.FullName,
            "src",
            "Vibe.UI",
            "wwwroot",
            "css",
            "vibe-base.css"
        );
    }

    [GeneratedRegex(@"--vibe-(?<name>[a-z0-9-]+):\s*(?<value>hsl\([^)]*\))")]
    private static partial Regex ColorToken();
}

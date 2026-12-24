using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Spectre.Console;
using Vibe.UI.CLI.Theming;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// The theme editor page in a real browser, judged by the CLI. Every file the page hands out is
/// downloaded and given to the CLI's own reader, stylesheet writer and contrast report, so the
/// page passes only if <c>vibe theme apply</c> would accept what it produced.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public sealed class ThemeEditorPageTests : E2ETestBase
{
    private const string Route = "/theme-editor";

    private readonly string downloads = Path.Combine(
        Path.GetTempPath(),
        "vibe-theme-editor-" + Guid.NewGuid().ToString("N")
    );

    private static string Stylesheet =>
        Path.Combine(
            OwnedServer.RepositoryRoot(),
            "src",
            "Vibe.UI",
            "wwwroot",
            "css",
            "vibe-base.css"
        );

    public override async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (Directory.Exists(downloads))
        {
            Directory.Delete(downloads, recursive: true);
        }
    }

    [Theory]
    [InlineData("Tide")]
    [InlineData("Ink")]
    [InlineData("Dune")]
    public async Task AnUneditedDownloadGivesTheStylesheetOfChoosingTheThemeByName(string name)
    {
        await NavigateAndWaitForBlazorAsync(Route);
        await StartFromAsync(name);

        var file = await DownloadAsync();
        var theme = ThemeInstaller.LoadFile(file);

        var expected = ThemeInstaller.Render(Stylesheet, ThemeInstaller.BuiltIn(name));
        Assert.Equal(expected, ThemeInstaller.Render(Stylesheet, theme));

        // The three themes give three different stylesheets, so the match above is this theme's.
        foreach (var other in new[] { "Tide", "Ink", "Dune" }.Where(other => other != name))
        {
            Assert.NotEqual(
                expected,
                ThemeInstaller.Render(Stylesheet, ThemeInstaller.BuiltIn(other))
            );
        }
    }

    [Fact]
    public async Task AnEditedDownloadIsAcceptedByTheCliUnchanged()
    {
        await NavigateAndWaitForBlazorAsync(Route);
        var builtIn = ThemeInstaller.BuiltIn("Tide");

        await Page.Locator("#te-name").FillAsync("Harbor Light");
        await TypeAsync("light", "primary", "#7a1f8f");
        // The hex typed is turned into hsl for the file, and that hsl shows as the same hex again.
        await Assertions
            .Expect(Page.Locator("#te-light-primary-picker"))
            .ToHaveValueAsync("#7a1f8f");
        await SetModeAsync("dark");
        await Page.Locator("#te-dark-background-picker").FillAsync("#102030");
        await Assertions
            .Expect(Page.Locator("#te-dark-background"))
            .ToHaveValueAsync("hsl(210 50% 12.5%)");
        var lightPrimary = await FieldAsync("light", "primary");
        var darkBackground = await FieldAsync("dark", "background");

        var file = await DownloadAsync();
        Assert.Equal("harbor-light.json", Path.GetFileName(file));

        var theme = ThemeInstaller.LoadFile(file);
        Assert.Equal("Harbor Light", theme.Name);
        Assert.False(theme.IsDefault);

        // What the page showed is what the file holds, and it is the edit, not the starting value.
        Assert.Equal(lightPrimary, Value(theme.Light, "primary"));
        Assert.NotEqual(Value(builtIn.Light, "primary"), lightPrimary);
        Assert.Equal(darkBackground, Value(theme.Dark, "background"));
        Assert.NotEqual(Value(builtIn.Dark, "background"), darkBackground);

        // Every other token is the starting theme's, in its order.
        Assert.Equal(
            builtIn.Light.Select(token => token.Key),
            theme.Light.Select(token => token.Key)
        );
        Assert.Equal(
            builtIn.Dark.Select(token => token.Key),
            theme.Dark.Select(token => token.Key)
        );

        var stylesheet = ThemeInstaller.Render(Stylesheet, theme);
        Assert.Contains($"  --vibe-primary: {lightPrimary};", stylesheet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheContrastReportAgreesWithTheCliPairForPair()
    {
        await NavigateAndWaitForBlazorAsync(Route);

        // A light grey for secondary text fails text pairs in light; a dark link fails in dark.
        await TypeAsync("light", "muted-foreground", "#a3abb0");
        await SetModeAsync("dark");
        await TypeAsync("dark", "link", "#203a4a");

        var rows = new List<ReportRow>();
        foreach (var mode in new[] { "light", "dark" })
        {
            await SetModeAsync(mode);
            rows.AddRange(await ReportAsync(mode));
        }

        var theme = ThemeInstaller.LoadFile(await DownloadAsync());

        // The page lists every pair the CLI measures, in its order, with the CLI's ratio.
        foreach (var (mode, tokens) in new[] { ("light", theme.Light), ("dark", theme.Dark) })
        {
            var values = tokens.ToDictionary(token => token.Key, token => token.Value);
            var page = rows.Where(row => row.Mode == mode).ToList();
            Assert.Equal(
                WcagContrast.Pairs.Select(pair =>
                    $"{pair.Foreground} on {pair.Background}, needs {Needs(pair.Minimum)}"
                ),
                page.Select(row => $"{row.Foreground} on {row.Background}, needs {row.Needs}")
            );
            Assert.Equal(
                WcagContrast.Pairs.Select(pair =>
                    Ratio(WcagContrast.Ratio(values[pair.Foreground], values[pair.Background]))
                ),
                page.Select(row => row.Ratio)
            );
        }

        // The page's failing rows are the lines the CLI prints when it applies this file.
        var expected = rows.Where(row => row.Fails)
            .Select(row =>
                $"  {row.Mode}: --vibe-{row.Foreground} on --vibe-{row.Background} is {row.Ratio}, needs {row.Needs}"
            )
            .ToList();
        Assert.Equal(expected, CliContrastLines(theme));

        // The theme has both kinds of verdict, so the agreement above is not all-pass or all-fail.
        Assert.Contains(rows, row => row.Fails && row.Needs == Needs(WcagContrast.Text));
        Assert.Contains(rows, row => !row.Fails && row.Needs == Needs(WcagContrast.NonText));
        Assert.Contains(rows, row => row.Mode == "light" && row.Fails);
        Assert.Contains(rows, row => row.Mode == "dark" && row.Fails);
    }

    [Theory]
    [InlineData("banana")]
    [InlineData("hsl(400 10% 10%)")]
    [InlineData("#12345")]
    [InlineData("rgb(10, 20, 30)")]
    [InlineData("")]
    public async Task AValueThatIsNotAColorIsRefusedAndNeverDownloaded(string input)
    {
        await NavigateAndWaitForBlazorAsync(Route);
        var before = await FieldAsync("light", "background");

        var field = Page.Locator("#te-light-background");
        await field.FillAsync(input);
        await field.PressAsync("Tab");

        await Assertions.Expect(field).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Page.Locator("#te-light-background-error")).ToBeVisibleAsync();

        var theme = ThemeInstaller.LoadFile(await DownloadAsync());
        Assert.Equal(before, Value(theme.Light, "background"));

        // Putting a color in clears the refusal, and that color is downloaded.
        await TypeAsync("light", "background", "#fafafa");
        await Assertions.Expect(field).ToHaveAttributeAsync("aria-invalid", "false");
        await Assertions.Expect(Page.Locator("#te-light-background-error")).ToHaveCountAsync(0);
        var fixedValue = await FieldAsync("light", "background");
        Assert.NotEqual(before, fixedValue);
        Assert.Equal(
            fixedValue,
            Value(ThemeInstaller.LoadFile(await DownloadAsync()).Light, "background")
        );
    }

    [Fact]
    public async Task AThemeWithNoNameCannotBeDownloaded()
    {
        await NavigateAndWaitForBlazorAsync(Route);

        await Page.Locator("#te-name").FillAsync("   ");

        await Assertions.Expect(Page.GetByTestId("te-download")).ToHaveCountAsync(0);
        await Assertions.Expect(Page.GetByTestId("te-download-blocked")).ToBeVisibleAsync();
        await Assertions
            .Expect(Page.Locator("#te-name"))
            .ToHaveAttributeAsync("aria-invalid", "true");
    }

    [Fact]
    public async Task TheCopiedCssHoldsTheEditedThemeInItsColorBlocks()
    {
        await NavigateAndWaitForBlazorAsync(Route);
        await TypeAsync("light", "accent", "#e0f2fe");

        var copied = await CopiedCssAsync();
        var theme = ThemeInstaller.LoadFile(await DownloadAsync());

        // Writing the downloaded theme into the copied blocks with the CLI changes nothing: they
        // already hold exactly that theme, between the markers the CLI writes to.
        Assert.Equal(copied, ThemeStylesheet.Render(copied, theme, "copied CSS"));
        Assert.Contains(
            $"  --vibe-accent: {Value(theme.Light, "accent")};",
            copied,
            StringComparison.Ordinal
        );
        Assert.StartsWith(":root {", copied, StringComparison.Ordinal);
        Assert.Contains(".dark {", copied, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheEditedColorsReachTheComponentsInThePreviewAndNothingElse()
    {
        await NavigateAndWaitForBlazorAsync(Route);
        var preview = Page.GetByTestId("te-preview");
        var pageBefore = await PageColorsAsync();

        await TypeAsync("light", "primary", "#7a1f8f");

        Assert.Equal(
            await FieldAsync("light", "primary"),
            await VariableAsync(preview, "--vibe-primary")
        );
        await Assertions
            .Expect(preview.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }))
            .ToHaveCSSAsync("background-color", "rgb(122, 31, 143)");
        Assert.Equal(pageBefore, await PageColorsAsync());

        // The dark preview takes the dark values. Each field is read before the check, because
        // reading a field switches the page to that field's mode.
        var lightPrimary = await FieldAsync("light", "primary");
        var darkPrimary = await FieldAsync("dark", "primary");
        Assert.NotEqual(lightPrimary, darkPrimary);
        Assert.Equal(darkPrimary, await VariableAsync(preview, "--vibe-primary"));
    }

    [Fact]
    public async Task TheEditorIsAnAppBarPageWithoutTheDocsRails()
    {
        await Page.SetViewportSizeAsync(1280, 900);
        await NavigateAndWaitForBlazorAsync("/getting-started");
        var primary = Page.GetByRole(AriaRole.Navigation, new() { Name = "Primary", Exact = true });

        // A doc page has the rails, and the documentation list does not carry the editor.
        await Assertions.Expect(Page.Locator(".docs-rail-nav")).ToBeVisibleAsync();
        await Assertions
            .Expect(Page.Locator(".docs-rail-nav a[href='theme-editor']"))
            .ToHaveCountAsync(0);

        await primary
            .GetByRole(AriaRole.Link, new() { Name = "Theme editor", Exact = true })
            .ClickAsync();
        await Page.ShouldComeToAsync(new Regex("/theme-editor$"));
        await Assertions.Expect(Page.Locator("[data-testid=te-tokens]")).ToBeVisibleAsync();
        await Assertions
            .Expect(primary.GetByRole(AriaRole.Link, new() { Name = "Theme editor", Exact = true }))
            .ToHaveAttributeAsync("aria-current", "true");
        await Assertions.Expect(Page.Locator(".docs-rail")).ToHaveCountAsync(0);

        // On a phone the app bar links are hidden, so the drawer carries it.
        await Page.SetViewportSizeAsync(390, 844);
        await NavigateAndWaitForBlazorAsync("/");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Open navigation menu", Exact = true })
            .ClickAsync();
        await Page.GetByRole(AriaRole.Navigation, new() { Name = "Tools", Exact = true })
            .GetByRole(AriaRole.Link, new() { Name = "Theme editor", Exact = true })
            .ClickAsync();
        await Page.ShouldComeToAsync(new Regex("/theme-editor$"));
        await Assertions.Expect(Page.Locator("[data-testid=te-tokens]")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task EveryColorControlIsNamedForItsToken()
    {
        await NavigateAndWaitForBlazorAsync(Route);

        foreach (var mode in new[] { "light", "dark" })
        {
            await SetModeAsync(mode);
            var tokens = ThemeInstaller.BuiltIn("Tide").Light.Select(token => token.Key).ToList();
            Assert.Equal(
                tokens.Count,
                await Page.Locator("[data-testid=te-tokens] [data-token]").CountAsync()
            );

            foreach (var token in tokens)
            {
                await Assertions
                    .Expect(Page.GetByLabel(token, new() { Exact = true }))
                    .ToHaveAttributeAsync("id", $"te-{mode}-{token}");
                await Assertions
                    .Expect(Page.GetByLabel($"{token}, color picker", new() { Exact = true }))
                    .ToHaveAttributeAsync("id", $"te-{mode}-{token}-picker");
            }
        }
    }

    private async Task StartFromAsync(string name)
    {
        await Page.Locator("#te-base").SelectOptionAsync(name);
        await Assertions
            .Expect(Page.Locator("#te-light-background"))
            .ToHaveValueAsync(Value(ThemeInstaller.BuiltIn(name).Light, "background"));
    }

    private async Task SetModeAsync(string mode)
    {
        await Page.Locator($"#te-mode-{mode}").ClickAsync();
        await Assertions
            .Expect(Page.Locator($"#te-mode-{mode}"))
            .ToHaveAttributeAsync("aria-pressed", "true");
    }

    /// <summary>Types into a token field and leaves it, which is when the page reads it.</summary>
    private async Task TypeAsync(string mode, string token, string text)
    {
        await SetModeAsync(mode);
        var field = Page.Locator($"#te-{mode}-{token}");
        await field.FillAsync(text);
        await field.PressAsync("Tab");
        await Assertions
            .Expect(field)
            .ToHaveValueAsync(new System.Text.RegularExpressions.Regex(@"^hsl\("));
    }

    private Task<string> FieldAsync(string mode, string token) =>
        ModeThenAsync(mode, () => Page.Locator($"#te-{mode}-{token}").InputValueAsync());

    private async Task<T> ModeThenAsync<T>(string mode, Func<Task<T>> read)
    {
        await SetModeAsync(mode);
        return await read();
    }

    private async Task<string> DownloadAsync()
    {
        Directory.CreateDirectory(downloads);
        var download = await Page.RunAndWaitForDownloadAsync(() =>
            Page.GetByTestId("te-download").ClickAsync()
        );
        var path = Path.Combine(
            downloads,
            Guid.NewGuid().ToString("N"),
            download.SuggestedFilename
        );
        await download.SaveAsAsync(path);
        return path;
    }

    private async Task<string> CopiedCssAsync()
    {
        var encoded = await Page.Locator(".te-copy-css").GetAttributeAsync("data-copy-text-b64");
        return Encoding.UTF8.GetString(Convert.FromBase64String(encoded!));
    }

    private async Task<IReadOnlyList<ReportRow>> ReportAsync(string mode)
    {
        var cells = await Page.Locator("[data-testid=te-contrast] tbody tr")
            .EvaluateAllAsync<string[][]>(
                """
                rows => rows.map(row => [
                    row.dataset.fg,
                    row.dataset.bg,
                    row.querySelector('[data-cell=ratio]').textContent.trim(),
                    row.querySelector('[data-cell=needs]').textContent.trim(),
                    row.dataset.result,
                    row.querySelector('[data-cell=result]').textContent.trim()
                ])
                """
            );

        return cells
            .Select(cell =>
            {
                // The verdict a reader sees, not only the attribute the test could read instead.
                Assert.Equal(cell[4] == "fail" ? "Fails" : "Passes", cell[5]);
                return new ReportRow(mode, cell[0], cell[1], cell[2], cell[3], cell[4] == "fail");
            })
            .ToList();
    }

    /// <summary>The per-pair lines <c>vibe theme apply</c> prints for the theme.</summary>
    private static IReadOnlyList<string> CliContrastLines(ThemeDefinition theme)
    {
        var output = new StringWriter();
        var console = AnsiConsole.Create(
            new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(output),
            }
        );
        console.Profile.Width = 1000;

        ThemeInstaller.ReportContrast(theme, console);

        var lines = output.ToString().Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        Assert.StartsWith("Warning:", lines[0], StringComparison.Ordinal);
        return lines.Skip(1).Where(line => line.Length > 0).ToList();
    }

    private Task<string[]> PageColorsAsync() =>
        Page.EvaluateAsync<string[]>(
            """
            () => [
                getComputedStyle(document.documentElement).getPropertyValue('--vibe-primary'),
                getComputedStyle(document.documentElement).getPropertyValue('--vibe-background'),
                getComputedStyle(document.querySelector('#te-mode-light')).backgroundColor
            ]
            """
        );

    private static Task<string> VariableAsync(ILocator element, string name) =>
        element.EvaluateAsync<string>(
            "(element, name) => getComputedStyle(element).getPropertyValue(name).trim()",
            name
        );

    private static string Value(IReadOnlyList<KeyValuePair<string, string>> tokens, string token) =>
        tokens.Single(pair => pair.Key == token).Value;

    private static string Ratio(double ratio) =>
        string.Create(CultureInfo.InvariantCulture, $"{ratio:0.00}:1");

    private static string Needs(double minimum) =>
        string.Create(CultureInfo.InvariantCulture, $"{minimum:0.0}:1");

    private sealed record ReportRow(
        string Mode,
        string Foreground,
        string Background,
        string Ratio,
        string Needs,
        bool Fails
    );
}

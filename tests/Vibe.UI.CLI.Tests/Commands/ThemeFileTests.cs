using System.Security.Cryptography;
using System.Text.Json.Nodes;
using FluentAssertions;
using Spectre.Console;
using Spectre.Console.Cli;
using Spectre.Console.Testing;
using Vibe.UI.CLI;
using Vibe.UI.CLI.Commands;
using Vibe.UI.CLI.Tests.Helpers;
using Vibe.UI.CLI.Theming;
using Xunit;

namespace Vibe.UI.CLI.Tests.Commands;

/// <summary>
/// <c>vibe init --theme &lt;file&gt;</c> and <c>vibe theme apply &lt;file&gt;</c>: a team's own
/// theme file, in the themes/*.json format, written into vibe-base.css between its markers.
/// </summary>
[Collection("SpectreConsole")]
public class ThemeFileTests : IDisposable
{
    private readonly string _root;
    private readonly IAnsiConsole _originalConsole;
    private TestConsole _console;

    public ThemeFileTests()
    {
        _root = Path.Combine(Path.GetTempPath(), $"vibe-theme-file-{Guid.NewGuid()}");
        Directory.CreateDirectory(_root);
        _originalConsole = AnsiConsole.Console;
        _console = UseConsole(interactive: false);
    }

    public static IEnumerable<object[]> BuiltInThemeFiles() =>
        BuiltInFiles().Select(file => new object[] { Path.GetFileName(file) });

    [Theory]
    [MemberData(nameof(BuiltInThemeFiles))]
    public async Task BuiltInThemesOwnFile_GivesTheSameStylesheetAsChoosingItByName(string fileName)
    {
        var file = Path.Combine(RepositoryRoot(), "themes", fileName);
        var name = ThemeFile.Load(file).Name;

        var byName = NewProject("by-name");
        _console = UseConsole(interactive: true);
        QueueBaseColor(name);
        (await RunInitAsync(byName, skipPrompts: false)).Should().Be(0);

        var byInitTheme = NewProject("init-theme");
        _console = UseConsole(interactive: false);
        (await RunInitAsync(byInitTheme, skipPrompts: true, themePath: file)).Should().Be(0);

        var byApply = NewProject("apply");
        (await RunInitAsync(byApply, skipPrompts: true)).Should().Be(0);
        (await RunApplyAsync(byApply, file)).Should().Be(0);

        var expected = await File.ReadAllBytesAsync(Stylesheet(byName));
        (await File.ReadAllBytesAsync(Stylesheet(byInitTheme))).Should().Equal(expected);
        (await File.ReadAllBytesAsync(Stylesheet(byApply))).Should().Equal(expected);
        File.ReadAllText(Stylesheet(byName)).Should().NotContain("fixture-default");
    }

    [Theory]
    [MemberData(nameof(BuiltInThemeFiles))]
    public async Task BuiltInThemeFile_ReportsNoContrastWarning(string fileName)
    {
        var project = NewProject("built-in");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);

        (await RunApplyAsync(project, Path.Combine(RepositoryRoot(), "themes", fileName)))
            .Should()
            .Be(0);

        _console.Output.Should().NotContain("WCAG");
    }

    [Fact]
    public async Task ApplyingTwice_GivesTheSameFileAsApplyingOnce()
    {
        var project = NewProject("twice");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        var file = WriteTheme(InventedTheme());

        (await RunApplyAsync(project, file)).Should().Be(0);
        var once = await File.ReadAllBytesAsync(Stylesheet(project));
        (await RunApplyAsync(project, file)).Should().Be(0);

        (await File.ReadAllBytesAsync(Stylesheet(project))).Should().Equal(once);
        File.ReadAllText(Stylesheet(project)).Should().Contain("--vibe-primary: hsl(160 60% 25%);");
    }

    public static IEnumerable<object[]> RefusedThemes() =>
        [
            ["not JSON", "{ \"name\": \"Harbor\", ", new[] { "is not valid JSON" }],
            ["not an object", "[]", new[] { "must be a JSON object" }],
            ["no name", Without(InventedTheme(), "name"), new[] { "has no \"name\"" }],
            ["no light", Without(InventedTheme(), "light"), new[] { "no \"light\" object" }],
            ["no dark", Without(InventedTheme(), "dark"), new[] { "no \"dark\" object" }],
            [
                "missing token",
                WithoutToken(InventedTheme(), "dark", "ring"),
                new[] { "\"dark\" has no \"ring\"" },
            ],
            [
                "not hsl",
                WithToken(InventedTheme(), "light", "primary", "#1a6b55"),
                new[] { "\"primary\" in \"light\"", "\"#1a6b55\"", "not an hsl(H S% L%) color" },
            ],
            [
                "text around hsl",
                WithToken(InventedTheme(), "dark", "card", "x hsl(0 0% 0%)"),
                new[] { "\"card\" in \"dark\"", "not an hsl(H S% L%) color" },
            ],
            [
                "out of range",
                WithToken(InventedTheme(), "light", "card", "hsl(0 0% 140%)"),
                new[] { "\"card\" in \"light\"" },
            ],
            [
                "hue out of range",
                WithToken(InventedTheme(), "dark", "muted", "hsl(400 10% 20%)"),
                new[] { "\"muted\" in \"dark\"" },
            ],
            [
                "saturation out of range",
                WithToken(InventedTheme(), "light", "accent", "hsl(200 120% 50%)"),
                new[] { "\"accent\" in \"light\"" },
            ],
            [
                "not a string",
                WithNumber(InventedTheme(), "light", "card", 12),
                new[] { "\"card\" in \"light\" is 12" },
            ],
            [
                "bad token name",
                WithToken(InventedTheme(), "light", "Primary; color: red", "hsl(0 0% 0%)"),
                new[] { "is not a token name" },
            ],
            [
                "duplicate token",
                InventedTheme().Replace("\"light\":{", "\"light\":{\"primary\":\"hsl(0 0% 0%)\","),
                new[] { "\"primary\" appears twice in \"light\"" },
            ],
        ];

    [Theory]
    [MemberData(nameof(RefusedThemes))]
    public async Task ThemeApply_RefusedFile_NamesTheProblemAndLeavesTheStylesheetUnchanged(
        string _,
        string json,
        string[] messageParts
    )
    {
        var project = NewProject("refused");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        var before = Hash(Stylesheet(project));
        _console = UseConsole(interactive: false);

        var result = await RunApplyAsync(project, WriteTheme(json));

        result.Should().Be(1);
        Hash(Stylesheet(project)).Should().Be(before);
        var output = Flatten(_console.Output);
        foreach (var part in messageParts)
        {
            output.Should().Contain(part);
        }
    }

    [Theory]
    [MemberData(nameof(RefusedThemes))]
    public async Task InitTheme_RefusedFile_WritesNothing(
        string _,
        string json,
        string[] messageParts
    )
    {
        var project = NewProject("refused-init");

        var result = await RunInitAsync(project, skipPrompts: true, themePath: WriteTheme(json));

        result.Should().Be(1);
        Directory
            .EnumerateFileSystemEntries(project)
            .Should()
            .ContainSingle()
            .Which.Should()
            .EndWith("Test.csproj");
        Flatten(_console.Output).Should().Contain(messageParts[0]);
    }

    [Fact]
    public async Task OneFailingTextPair_IsReported_AndTheThemeIsStillApplied()
    {
        // sidebar-foreground and ring each appear in exactly one pair. The text pair is under
        // 4.5:1 and must be reported; the non-text pair is under 4.5:1 but over its own 3:1 and
        // must not be.
        const string sidebarForeground = "hsl(220 6% 52%)";
        const string ring = "hsl(220 6% 40%)";
        var theme = JsonNode.Parse(InventedTheme())!;
        var sidebarBackground = theme["light"]!["sidebar-background"]!.GetValue<string>();
        var background = theme["light"]!["background"]!.GetValue<string>();
        WcagContrast.Ratio(sidebarForeground, sidebarBackground).Should().BeInRange(3.0, 4.49);
        WcagContrast.Ratio(ring, background).Should().BeInRange(3.0, 4.49);
        theme["light"]!["sidebar-foreground"] = sidebarForeground;
        theme["light"]!["ring"] = ring;

        var project = NewProject("contrast");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        _console = UseConsole(interactive: false);

        var result = await RunApplyAsync(project, WriteTheme(theme.ToJsonString()));

        result.Should().Be(0);
        File.ReadAllText(Stylesheet(project))
            .Should()
            .Contain($"--vibe-sidebar-foreground: {sidebarForeground};");
        var output = Flatten(_console.Output);
        output.Should().Contain("1 token pair(s)");
        output
            .Should()
            .Contain(
                "light: --vibe-sidebar-foreground on --vibe-sidebar-background is 3.85:1, needs 4.5:1"
            );
        output.Should().NotContain("--vibe-ring on");
    }

    [Fact]
    public async Task InitTheme_ReportsContrast_AndExitsZero()
    {
        var theme = JsonNode.Parse(InventedTheme())!;
        theme["dark"]!["sidebar-foreground"] = theme["dark"]![
            "sidebar-background"
        ]!.GetValue<string>();
        var project = NewProject("init-contrast");

        var result = await RunInitAsync(
            project,
            skipPrompts: true,
            themePath: WriteTheme(theme.ToJsonString())
        );

        result.Should().Be(0);
        Flatten(_console.Output)
            .Should()
            .Contain("dark: --vibe-sidebar-foreground on --vibe-sidebar-background is 1.00:1");
    }

    [Fact]
    public async Task VibeThemeApply_FromTheCommandLine_AppliesTheFile()
    {
        // The command tree Program.cs runs, so the branch and command names are what is tested.
        var project = NewProject("command-line");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        var app = new CommandApp();
        app.Configure(CliApp.Configure);

        var result = await app.RunAsync([
            "theme",
            "apply",
            WriteTheme(InventedTheme()),
            "--path",
            project,
        ]);

        result.Should().Be(0);
        File.ReadAllText(Stylesheet(project)).Should().Contain("--vibe-primary: hsl(160 60% 25%);");
    }

    [Fact]
    public async Task ThemeApply_MissingFile_IsRefused()
    {
        var project = NewProject("missing-file");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        var before = Hash(Stylesheet(project));

        var result = await RunApplyAsync(project, Path.Combine(_root, "no-such-theme.json"));

        result.Should().Be(1);
        Hash(Stylesheet(project)).Should().Be(before);
        Flatten(_console.Output).Should().Contain("Theme file not found");
    }

    [Fact]
    public void ContrastRatio_ColorItCannotMeasure_IsRefusedNotGuessed()
    {
        // The library's contrast tests read values out of the stylesheet, where an hsl() with an
        // alpha could appear. The formula refuses it rather than measuring something else.
        var act = () => WcagContrast.Ratio("hsl(0 0% 0% / 50%)", "hsl(0 0% 100%)");

        act.Should().Throw<FormatException>().WithMessage("*hsl(0 0% 0% / 50%)*");
    }

    [Fact]
    public void BuiltIn_UnknownName_IsRefused()
    {
        var act = () => ThemeInstaller.BuiltIn("Nonexistent");

        act.Should().Throw<ThemeException>().WithMessage("Unknown base color: Nonexistent*");
    }

    [Fact]
    public async Task ThemeApply_UninitializedProject_IsRefused()
    {
        var project = NewProject("uninitialized");

        var result = await RunApplyAsync(project, WriteTheme(InventedTheme()));

        result.Should().Be(1);
        Flatten(_console.Output).Should().Contain("not initialized");
    }

    [Fact]
    public async Task ThemeApply_NoStylesheet_IsRefusedNotSilentlySkipped()
    {
        var project = NewProject("no-stylesheet");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        File.Delete(Stylesheet(project));

        var result = await RunApplyAsync(project, WriteTheme(InventedTheme()));

        result.Should().Be(1);
        File.Exists(Stylesheet(project)).Should().BeFalse();
        Flatten(_console.Output).Should().Contain("does not exist");
    }

    [Fact]
    public async Task ThemeApply_StylesheetWithoutMarkers_IsRefused()
    {
        var project = NewProject("no-markers");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        await File.WriteAllTextAsync(
            Stylesheet(project),
            ":root {\n  --vibe-primary: hsl(0 0% 0%);\n}\n"
        );
        var before = Hash(Stylesheet(project));

        var result = await RunApplyAsync(project, WriteTheme(InventedTheme()));

        result.Should().Be(1);
        Hash(Stylesheet(project)).Should().Be(before);
        Flatten(_console.Output).Should().Contain("marker pair");
    }

    [Fact]
    public async Task ThemeApply_TabIndentedMarkers_AreRefusedWithHowToFixThem()
    {
        // A formatter that re-indents the stylesheet with tabs leaves no two spaces before the
        // markers. The theme is refused rather than written somewhere unexpected, and the
        // message says what to do.
        var project = NewProject("tab-indented");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        var css = await File.ReadAllTextAsync(Stylesheet(project));
        await File.WriteAllTextAsync(
            Stylesheet(project),
            css.Replace("  /* vibe:colors:", "\t/* vibe:colors:")
        );
        var before = Hash(Stylesheet(project));

        var result = await RunApplyAsync(project, WriteTheme(InventedTheme()));

        result.Should().Be(1);
        Hash(Stylesheet(project)).Should().Be(before);
        Flatten(_console.Output).Should().Contain("put at least two spaces back before those");
    }

    [Fact]
    public async Task ThemeApply_MarkersIndentedDeeper_StillTakeTheTheme()
    {
        // Two spaces or more before a marker is enough: a deeper indent is still found, the theme
        // is written between the markers, and the marker lines keep their own indent.
        var project = NewProject("deeper");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        var css = await File.ReadAllTextAsync(Stylesheet(project));
        await File.WriteAllTextAsync(
            Stylesheet(project),
            css.Replace("  /* vibe:colors:", "    /* vibe:colors:")
        );

        var result = await RunApplyAsync(project, WriteTheme(InventedTheme()));

        result.Should().Be(0);
        var themed = await File.ReadAllTextAsync(Stylesheet(project));
        themed.Should().Contain("    /* vibe:colors:light:start */\n  --vibe-background:");
        themed.Should().Contain("--vibe-primary: hsl(160 60% 25%);\n");
        themed.Should().NotContain("fixture-default");
    }

    [Fact]
    public async Task ThemeApply_TokenTheBuiltInThemesDoNotDefine_IsWrittenInFileOrder()
    {
        // A brand may add tokens of its own (used by its own CSS). They are written with the rest,
        // after the tokens they follow in the file, in both modes.
        var theme = JsonNode.Parse(InventedTheme())!;
        theme["light"]!["brand-accent"] = "hsl(20 80% 45%)";
        theme["dark"]!["brand-accent"] = "hsl(20 70% 60%)";
        var project = NewProject("extra-token");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);

        var result = await RunApplyAsync(project, WriteTheme(theme.ToJsonString()));

        result.Should().Be(0);
        var css = await File.ReadAllTextAsync(Stylesheet(project));
        var lightEnd = css.IndexOf("/* vibe:colors:light:end */", StringComparison.Ordinal);
        var darkEnd = css.IndexOf("/* vibe:colors:dark:end */", StringComparison.Ordinal);
        css.IndexOf("--vibe-brand-accent: hsl(20 80% 45%);", StringComparison.Ordinal)
            .Should()
            .BeInRange(0, lightEnd);
        css.IndexOf("--vibe-brand-accent: hsl(20 70% 60%);", StringComparison.Ordinal)
            .Should()
            .BeInRange(lightEnd, darkEnd);
    }

    [Fact]
    public async Task ThemeApply_StylesheetWithAnAppendedColorScheme_IsRefused()
    {
        // What vibe init appended before themes were written between the markers. Left in place
        // it would override the theme, so the command stops and says where it is.
        var project = NewProject("appended");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        await File.AppendAllTextAsync(
            Stylesheet(project),
            "\n\n/* ============================================\n   Color scheme: Ink\n   Generated by Vibe.UI CLI\n   ============================================ */\n\n:root {\n  --vibe-primary: hsl(0 0% 0%);\n}\n"
        );
        var before = Hash(Stylesheet(project));

        var result = await RunApplyAsync(project, WriteTheme(InventedTheme()));

        result.Should().Be(1);
        Hash(Stylesheet(project)).Should().Be(before);
        Flatten(_console.Output).Should().Contain("Generated by Vibe.UI CLI");
    }

    [Fact]
    public async Task ThemeApply_KeepsAWindowsLineEndingStylesheetInWindowsLineEndings()
    {
        var project = NewProject("crlf");
        (await RunInitAsync(project, skipPrompts: true)).Should().Be(0);
        var lf = await File.ReadAllTextAsync(Stylesheet(project));
        await File.WriteAllTextAsync(Stylesheet(project), lf.Replace("\n", "\r\n"));

        (await RunApplyAsync(project, WriteTheme(InventedTheme()))).Should().Be(0);

        var css = await File.ReadAllTextAsync(Stylesheet(project));
        css.Should().Contain("--vibe-primary: hsl(160 60% 25%);\r\n");
        css.Replace("\r\n", "").Should().NotContain("\n");
    }

    [Fact]
    public void EveryTokenTheContrastPairsMeasure_IsATokenAThemeFileMustDefine()
    {
        var required = ThemeFile.Load(BuiltInFiles().First());
        foreach (var tokens in new[] { required.Light, required.Dark })
        {
            var names = tokens.Select(token => token.Key).ToHashSet();
            foreach (var pair in WcagContrast.Pairs)
            {
                names.Should().Contain(pair.Foreground);
                names.Should().Contain(pair.Background);
            }
        }
    }

    // An invented brand theme: Ink's tokens with a primary of its own.
    private static string InventedTheme()
    {
        var theme = JsonNode.Parse(
            File.ReadAllText(Path.Combine(RepositoryRoot(), "themes", "ink.json"))
        )!;
        theme["name"] = "Harbor";
        theme.AsObject().Remove("default");
        theme["light"]!["primary"] = "hsl(160 60% 25%)";
        return theme.ToJsonString();
    }

    private static string Without(string json, string property)
    {
        var theme = JsonNode.Parse(json)!.AsObject();
        theme.Remove(property);
        return theme.ToJsonString();
    }

    private static string WithoutToken(string json, string mode, string token)
    {
        var theme = JsonNode.Parse(json)!;
        theme[mode]!.AsObject().Remove(token);
        return theme.ToJsonString();
    }

    private static string WithNumber(string json, string mode, string token, int value)
    {
        var theme = JsonNode.Parse(json)!;
        theme[mode]![token] = value;
        return theme.ToJsonString();
    }

    private static string WithToken(string json, string mode, string token, string value)
    {
        var theme = JsonNode.Parse(json)!;
        theme[mode]![token] = value;
        return theme.ToJsonString();
    }

    private string WriteTheme(string json)
    {
        var path = Path.Combine(_root, $"theme-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        return path;
    }

    private string NewProject(string name)
    {
        var path = Path.Combine(_root, name);
        Directory.CreateDirectory(path);
        File.WriteAllText(
            Path.Combine(path, "Test.csproj"),
            @"<Project Sdk=""Microsoft.NET.Sdk"" />"
        );
        return path;
    }

    private static string Stylesheet(string project) =>
        Path.Combine(project, "wwwroot", "css", "vibe-base.css");

    private static string Hash(string path) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    // Spectre wraps long lines at the console width; the messages are checked as one line.
    private static string Flatten(string output) =>
        string.Join(" ", output.Split('\n').Select(line => line.TrimEnd())).Replace("  ", " ");

    private static Task<int> RunInitAsync(
        string project,
        bool skipPrompts,
        string? themePath = null
    )
    {
        var settings = new InitCommand.Settings
        {
            SkipPrompts = skipPrompts,
            ProjectPath = project,
            ThemePath = themePath,
        };
        return new InitCommand().ExecuteAsync(
            new CommandContext([], new TestRemainingArguments(), "init", null),
            settings
        );
    }

    private static Task<int> RunApplyAsync(string project, string themePath) =>
        new ThemeApplyCommand().ExecuteAsync(
            new CommandContext([], new TestRemainingArguments(), "apply", null),
            new ThemeApplyCommand.Settings { ThemePath = themePath, ProjectPath = project }
        );

    // The prompt offers the default theme first, then the others in file order.
    private void QueueBaseColor(string name)
    {
        var themes = BuiltInFiles().Select(ThemeFile.Load).ToArray();
        var order = themes
            .Where(theme => theme.IsDefault)
            .Concat(themes.Where(theme => !theme.IsDefault))
            .Select(theme => theme.Name)
            .ToList();

        _console.Input.PushTextWithEnter("Components/vibe");
        for (var press = 0; press < order.IndexOf(name); press++)
        {
            _console.Input.PushKey(ConsoleKey.DownArrow);
        }

        _console.Input.PushKey(ConsoleKey.Enter);
    }

    private static TestConsole UseConsole(bool interactive)
    {
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = interactive;
        console.Profile.Width = 400;
        AnsiConsole.Console = console;
        return console;
    }

    private static IEnumerable<string> BuiltInFiles() =>
        Directory
            .EnumerateFiles(Path.Combine(RepositoryRoot(), "themes"), "*.json")
            .OrderBy(Path.GetFileNameWithoutExtension, StringComparer.Ordinal);

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Vibe.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("The tests run from inside the repository.");
    }

    public void Dispose()
    {
        AnsiConsole.Console = _originalConsole;
        _console.Dispose();
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }
}

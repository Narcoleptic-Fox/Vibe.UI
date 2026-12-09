using FluentAssertions;
using Spectre.Console;
using Spectre.Console.Cli;
using Spectre.Console.Testing;
using Vibe.UI.CLI.Commands;
using Vibe.UI.CLI.Tests.Helpers;
using Vibe.UI.CLI.Theming;
using Xunit;

namespace Vibe.UI.CLI.Tests.Commands;

/// <summary>
/// Drives InitCommand through its prompts. The base color is only selectable interactively
/// (--yes always means the default theme), so these are the only tests that reach the color scheme output.
/// </summary>
[Collection("SpectreConsole")]
public class InitCommandInteractiveTests : IDisposable
{
    // The prompt offers the default first, then every other palette in themes/*.json by name.
    // Read from the same definitions the CLI is generated from, so this cannot drift from it.
    private static readonly string DefaultTheme = Palettes()
        .Single(palette => palette.IsDefault)
        .Name;

    private static readonly string[] PromptOrder =
    [
        DefaultTheme,
        .. Palettes().Select(palette => palette.Name).Where(name => name != DefaultTheme),
    ];

    private readonly string _testProjectPath;
    private readonly IAnsiConsole _originalConsole;
    private readonly TestConsole _console;

    public InitCommandInteractiveTests()
    {
        _testProjectPath = Path.Combine(
            Path.GetTempPath(),
            $"vibe-init-interactive-{Guid.NewGuid()}"
        );
        Directory.CreateDirectory(_testProjectPath);
        File.WriteAllText(
            Path.Combine(_testProjectPath, "Test.csproj"),
            @"<Project Sdk=""Microsoft.NET.Sdk"" />"
        );

        _originalConsole = AnsiConsole.Console;
        _console = new TestConsole();
        _console.Profile.Capabilities.Interactive = true;
        _console.Profile.Capabilities.Ansi = true;
        AnsiConsole.Console = _console;
    }

    public static IEnumerable<object[]> SelectablePalettes() =>
        Palettes().Select(palette => new object[] { palette.Name });

    [Theory]
    [MemberData(nameof(SelectablePalettes))]
    public async Task ExecuteAsync_SelectedBaseColor_WritesThatThemeBetweenTheMarkers(
        string baseColor
    )
    {
        var palette = Palettes().Single(candidate => candidate.Name == baseColor);
        QueuePromptAnswers(componentDirectory: "Components/vibe", baseColor);

        var result = await RunInitAsync();

        result.Should().Be(0);
        var css = await ReadVibeBaseCssAsync();

        // Exactly the definition's tokens, in its order, in each block; nothing appended, and the
        // stylesheet outside the markers kept.
        Block(css, "light").Should().Be(Lines(palette.Light));
        Block(css, "dark").Should().Be(Lines(palette.Dark));
        css.Should().Contain("--vibe-radius: fixture-outside-the-markers;");
        css.Should().NotContain("fixture-default");
        css.Should().NotContain("Color scheme:");
    }

    private static string Block(string css, string mode)
    {
        var start = $"/* vibe:colors:{mode}:start */\n";
        var from = css.IndexOf(start, StringComparison.Ordinal) + start.Length;
        var to = css.IndexOf($"  /* vibe:colors:{mode}:end */", StringComparison.Ordinal);
        return css[from..to];
    }

    private static string Lines(IReadOnlyList<KeyValuePair<string, string>> tokens) =>
        string.Concat(tokens.Select(token => $"  --vibe-{token.Key}: {token.Value};\n"));

    [Fact]
    public async Task ExecuteAsync_CustomComponentDirectory_IsCreatedAndSaved()
    {
        QueuePromptAnswers(componentDirectory: "Shared/Ui", baseColor: DefaultTheme);

        var result = await RunInitAsync();

        result.Should().Be(0);
        Directory.Exists(Path.Combine(_testProjectPath, "Shared", "Ui")).Should().BeTrue();
        var config = await File.ReadAllTextAsync(Path.Combine(_testProjectPath, "vibe.json"));
        config.Should().Contain("Shared/Ui");
    }

    [Fact]
    public async Task ExecuteAsync_ComponentDirectoryOutsideProject_IsRejected()
    {
        QueuePromptAnswers(componentDirectory: "../outside", baseColor: DefaultTheme);

        var act = RunInitAsync;

        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*within the project directory*");
        File.Exists(Path.Combine(_testProjectPath, "vibe.json")).Should().BeFalse();
    }

    // The built-in themes, read with the CLI's own theme reader from the definitions the CLI is
    // generated from.
    private static IReadOnlyList<ThemeDefinition> Palettes()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Vibe.slnx")))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull("the tests run from inside the repository");

        return Directory
            .EnumerateFiles(Path.Combine(directory!.FullName, "themes"), "*.json")
            .OrderBy(Path.GetFileNameWithoutExtension, StringComparer.Ordinal)
            .Select(ThemeFile.Load)
            .ToArray();
    }

    private void QueuePromptAnswers(string componentDirectory, string baseColor)
    {
        _console.Input.PushTextWithEnter(componentDirectory);

        var downPresses = Array.IndexOf(PromptOrder, baseColor);
        downPresses.Should().BeGreaterThanOrEqualTo(0, "the color must be one the prompt offers");
        for (var press = 0; press < downPresses; press++)
        {
            _console.Input.PushKey(ConsoleKey.DownArrow);
        }

        _console.Input.PushKey(ConsoleKey.Enter);
    }

    private Task<int> RunInitAsync()
    {
        var settings = new InitCommand.Settings
        {
            SkipPrompts = false,
            ProjectPath = _testProjectPath,
        };
        var context = new CommandContext(
            Array.Empty<string>(),
            new TestRemainingArguments(),
            "init",
            null
        );

        return new InitCommand().ExecuteAsync(context, settings);
    }

    private Task<string> ReadVibeBaseCssAsync() =>
        File.ReadAllTextAsync(Path.Combine(_testProjectPath, "wwwroot", "css", "vibe-base.css"));

    public void Dispose()
    {
        AnsiConsole.Console = _originalConsole;
        _console.Dispose();

        if (Directory.Exists(_testProjectPath))
        {
            Directory.Delete(_testProjectPath, true);
        }
    }
}

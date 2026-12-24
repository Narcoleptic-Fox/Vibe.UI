using FluentAssertions;
using Spectre.Console;
using Spectre.Console.Cli;
using Spectre.Console.Testing;
using Vibe.UI.CLI.Commands;
using Vibe.UI.CLI.Models;
using Vibe.UI.CLI.Services;
using Vibe.UI.CLI.Tests.Helpers;
using Xunit;

namespace Vibe.UI.CLI.Tests.Commands;

/// <summary>
/// The copied source is the app's own, so <c>vibe update</c> keeps a component someone edited
/// and shows how it differs, unless <c>--force</c> says to replace it.
/// </summary>
[Collection("SpectreConsole")]
public class UpdateEditedComponentTests : IDisposable
{
    private const string Edit = "@* our own change *@";

    private readonly string _root;
    private readonly IAnsiConsole _originalConsole;
    private readonly TestConsole _console;

    public UpdateEditedComponentTests()
    {
        _root = Path.Combine(Path.GetTempPath(), $"vibe-update-edited-{Guid.NewGuid()}");
        Directory.CreateDirectory(_root);
        _originalConsole = AnsiConsole.Console;
        _console = new TestConsole();
        _console.Profile.Width = 400;
        AnsiConsole.Console = _console;
    }

    [Theory]
    [InlineData("button")]
    [InlineData(null)]
    public async Task An_edited_component_is_kept_and_the_difference_shown(string? component)
    {
        await InitializeAsync();
        await InstallOlderAsync("Button.razor", "old markup");
        await InstallOlderAsync("Button.razor.css", "old style");
        await File.WriteAllTextAsync(ComponentFile("Button.razor"), Edit);

        (await UpdateAsync(component)).Should().Be(0);

        (await ReadAsync("Button.razor")).Should().Be(Edit);
        (await ReadAsync("Button.razor.css"))
            .Should()
            .Be("old style", "markup and stylesheet of two versions do not belong together");
        _console
            .Output.Should()
            .Contain("Skipped Button")
            .And.Contain("you edited it, and this CLI has a different version")
            .And.Contain($"- {Edit}")
            .And.Contain("+ @namespace Vibe.UI.Components")
            .And.Contain("--force");
    }

    [Fact]
    public async Task An_edit_to_the_stylesheet_alone_keeps_the_component()
    {
        await InitializeAsync();
        await InstallOlderAsync("Button.razor", "old markup");
        await InstallOlderAsync("Button.razor.css", "old style");
        await File.WriteAllTextAsync(ComponentFile("Button.razor.css"), ".mine { }");

        (await UpdateAsync("button")).Should().Be(0);

        (await ReadAsync("Button.razor")).Should().Be("old markup");
        (await ReadAsync("Button.razor.css")).Should().Be(".mine { }");
    }

    [Fact]
    public async Task Updating_all_skips_the_edited_one_and_updates_the_rest()
    {
        await InitializeAsync();
        await InstallOlderAsync("Button.razor", "old markup");
        await InstallOlderAsync("Checkbox.razor", "old markup");
        await File.WriteAllTextAsync(ComponentFile("Button.razor"), Edit);

        (await UpdateAsync(null)).Should().Be(0);

        (await ReadAsync("Button.razor")).Should().Be(Edit);
        (await ReadAsync("Checkbox.razor")).Should().Contain("vibe-checkbox");
        _console.Output.Should().Contain("1 updated, 1 skipped: Button");
    }

    [Theory]
    [InlineData("button")]
    [InlineData(null)]
    public async Task Force_replaces_it_and_keeps_a_copy(string? component)
    {
        await InitializeAsync();
        await InstallOlderAsync("Button.razor", "old markup");
        await File.WriteAllTextAsync(ComponentFile("Button.razor"), Edit);

        (await UpdateAsync(component, force: true)).Should().Be(0);

        (await ReadAsync("Button.razor")).Should().Contain("vibe-button");
        (await BackupsAsync()).Should().ContainSingle().Which.Should().Be(Edit);
        _console.Output.Should().NotContain("Skipped");
    }

    [Fact]
    public async Task A_file_with_no_record_is_kept_and_force_still_copies_it()
    {
        // As when .vibe was not committed. Edited or only old: the CLI cannot know.
        await InitializeAsync();
        Directory.CreateDirectory(Path.Combine(_root, "Components"));
        await File.WriteAllTextAsync(ComponentFile("Button.razor"), Edit);

        (await UpdateAsync("button")).Should().Be(0);
        (await ReadAsync("Button.razor")).Should().Be(Edit);
        _console.Output.Should().Contain("there is no record of whether you edited it");

        (await UpdateAsync("button", force: true)).Should().Be(0);
        (await ReadAsync("Button.razor")).Should().Contain("vibe-button");
        (await BackupsAsync()).Should().ContainSingle().Which.Should().Be(Edit);
    }

    [Fact]
    public async Task An_edit_to_the_current_version_is_not_reported_as_missing_anything()
    {
        await InitializeAsync();
        await new ComponentService().InstallComponentAsync(_root, "Components", "button");
        await File.AppendAllTextAsync(ComponentFile("Button.razor"), Edit);

        (await UpdateAsync("button")).Should().Be(0);

        (await ReadAsync("Button.razor")).Should().EndWith(Edit);
        _console.Output.Should().Contain("nothing newer").And.NotContain($"- {Edit}");

        (await UpdateAsync("button", wholeDiff: true)).Should().Be(0);
        _console.Output.Should().Contain(Edit);
    }

    [Fact]
    public async Task A_newer_stylesheet_beside_edited_current_markup_is_reported()
    {
        await InitializeAsync();
        await new ComponentService().InstallComponentAsync(_root, "Components", "button");
        await InstallOlderAsync("Button.razor.css", "old style");
        await File.AppendAllTextAsync(ComponentFile("Button.razor"), Edit);

        (await UpdateAsync("button")).Should().Be(0);

        _console.Output.Should().Contain("this CLI has a different version");
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task Other_line_endings_are_not_an_edit(string newLine)
    {
        // Git checks files out with the platform's line endings.
        await InitializeAsync();
        await InstallOlderAsync("Button.razor", newLine == "\n" ? "one\r\ntwo\r\n" : "one\ntwo\n");
        await File.WriteAllTextAsync(ComponentFile("Button.razor"), $"one{newLine}two{newLine}");

        (await UpdateAsync("button")).Should().Be(0);

        (await ReadAsync("Button.razor")).Should().Contain("vibe-button");
    }

    [Fact]
    public async Task A_record_written_on_Windows_is_found_anywhere()
    {
        await InitializeAsync();
        await InstallOlderAsync("Button.razor", "old markup");
        var checksums = Path.Combine(_root, ".vibe", "checksums.json");
        var json = await File.ReadAllTextAsync(checksums);
        await File.WriteAllTextAsync(
            checksums,
            json.Replace("Components/Button.razor", @"Components\\Button.razor")
        );

        (await UpdateAsync("button")).Should().Be(0);

        (await ReadAsync("Button.razor")).Should().Contain("vibe-button");
    }

    [Fact]
    public async Task A_long_difference_is_shortened_unless_all_of_it_is_asked_for()
    {
        await InitializeAsync();
        await InstallOlderAsync("Button.razor", "old markup");
        var mine = string.Join('\n', Enumerable.Range(1, 100).Select(line => $"mine {line}."));
        await File.WriteAllTextAsync(ComponentFile("Button.razor"), mine);

        (await UpdateAsync("button")).Should().Be(0);
        _console
            .Output.Should()
            .Contain("mine 1.")
            .And.NotContain("mine 100.")
            .And.Contain("vibe update button --diff");

        (await UpdateAsync("button", wholeDiff: true)).Should().Be(0);
        _console.Output.Should().Contain("mine 100.");
    }

    [Fact]
    public async Task A_kept_component_is_not_given_what_only_its_new_version_needs()
    {
        await InitializeAsync();
        await InstallOlderAsync("Select.razor", "old markup");
        await File.WriteAllTextAsync(ComponentFile("Select.razor"), Edit);

        (await UpdateAsync(null)).Should().Be(0);

        File.Exists(ComponentFile("Icon.razor")).Should().BeFalse();
    }

    [Fact]
    public void The_difference_keeps_nearby_lines_and_marks_what_it_left_out()
    {
        var before = string.Join('\n', "a", "b", "c", "d", "e", "f", "g", "h", "i");
        var after = string.Join('\n', "a", "B", "c", "d", "e", "f", "g", "h", "i", "j");

        LineDiff
            .Compare(before, after)
            .Select(line => $"{line.Kind} {line.Text}")
            .Should()
            .Equal(
                "Same a",
                "Removed b",
                "Added B",
                "Same c",
                "Same d",
                "Gap ...",
                "Same h",
                "Same i",
                "Added j"
            );
    }

    private string ComponentFile(string name) => Path.Combine(_root, "Components", name);

    private Task<string> ReadAsync(string name) => File.ReadAllTextAsync(ComponentFile(name));

    private Task InstallOlderAsync(string name, string content) =>
        OlderInstall.WriteAsync(_root, ComponentFile(name), content);

    private Task<string[]> BackupsAsync() =>
        Task.WhenAll(
            Directory
                .GetFiles(Path.Combine(_root, ".vibe", "backups"))
                .Select(file => File.ReadAllTextAsync(file))
        );

    private Task InitializeAsync() =>
        new ConfigService().SaveConfigAsync(
            _root,
            new VibeConfig
            {
                ProjectType = "Blazor WebAssembly",
                Theme = "light",
                ComponentsDirectory = "Components",
                CssVariables = true,
            }
        );

    private Task<int> UpdateAsync(string? component, bool force = false, bool wholeDiff = false) =>
        new UpdateCommand().ExecuteAsync(
            new CommandContext([], new TestRemainingArguments(), "update", null),
            new UpdateCommand.Settings
            {
                Component = component,
                SkipPrompts = true,
                Force = force,
                WholeDiff = wholeDiff,
                ProjectPath = _root,
            }
        );

    public void Dispose()
    {
        AnsiConsole.Console = _originalConsole;
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }
}

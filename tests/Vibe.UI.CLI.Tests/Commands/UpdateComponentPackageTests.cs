using System.Xml.Linq;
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
/// A component can come to need a package after an app copied it. <c>vibe update</c> then has to
/// leave the project referencing it, as <c>vibe add</c> does, or the refreshed file does not
/// compile. Each test starts from a component copied without its package, as an older CLI left it.
/// </summary>
[Collection("SpectreConsole")]
public class UpdateComponentPackageTests : IDisposable
{
    private const string QuickGrid = ComponentPackages.QuickGrid;
    private const string OldSource = "copied by an older CLI";

    private readonly string _root;
    private readonly string _projectFile;
    private readonly IAnsiConsole _originalConsole;
    private readonly TestConsole _console;

    public UpdateComponentPackageTests()
    {
        _root = Path.Combine(Path.GetTempPath(), $"vibe-update-package-{Guid.NewGuid()}");
        Directory.CreateDirectory(_root);
        _projectFile = Path.Combine(_root, "App.csproj");
        _originalConsole = AnsiConsole.Console;
        _console = new TestConsole();
        _console.Profile.Width = 400;
        AnsiConsole.Console = _console;
    }

    [Theory]
    [InlineData("vibegrid")]
    [InlineData(null)]
    public async Task Updating_adds_the_package_the_component_needs(string? component)
    {
        await InitializeAsync(PlainProject, "VibeGrid");

        (await UpdateAsync(component)).Should().Be(0);

        QuickGridItems(_projectFile, "PackageReference")
            .Should()
            .ContainSingle()
            .Which.Attribute("Version")!
            .Value.Should()
            .Be(ComponentPackages.VersionOf(QuickGrid));
        (await File.ReadAllTextAsync(ComponentFile("VibeGrid"))).Should().NotBe(OldSource);
        _console.Output.Should().Contain($"Added a reference to {QuickGrid}");
    }

    [Theory]
    [InlineData("vibegrid")]
    [InlineData(null)]
    public async Task Updating_twice_adds_it_once(string? component)
    {
        await InitializeAsync(PlainProject, "VibeGrid");

        (await UpdateAsync(component)).Should().Be(0);
        var afterFirst = await File.ReadAllBytesAsync(_projectFile);
        (await UpdateAsync(component)).Should().Be(0);

        (await File.ReadAllBytesAsync(_projectFile)).Should().Equal(afterFirst);
    }

    [Fact]
    public async Task A_version_the_app_already_chose_is_left_alone()
    {
        await InitializeAsync(
            """
            <Project Sdk="Microsoft.NET.Sdk.Web">
              <ItemGroup>
                <PackageReference Include="Microsoft.AspNetCore.Components.QuickGrid" Version="10.0.1" />
              </ItemGroup>
            </Project>
            """,
            "VibeGrid"
        );
        var before = await File.ReadAllBytesAsync(_projectFile);

        (await UpdateAsync("vibegrid")).Should().Be(0);

        (await File.ReadAllBytesAsync(_projectFile)).Should().Equal(before);
    }

    [Theory]
    [InlineData("button")]
    [InlineData(null)]
    public async Task Components_that_need_no_package_do_not_touch_the_project_file(string? component)
    {
        await InitializeAsync(PlainProject, "Button");
        var before = await File.ReadAllBytesAsync(_projectFile);

        (await UpdateAsync(component)).Should().Be(0);

        (await File.ReadAllBytesAsync(_projectFile)).Should().Equal(before);
    }

    [Fact]
    public async Task Under_central_package_management_the_version_goes_in_the_packages_file()
    {
        var packagesFile = Path.Combine(_root, CentralPackageManagement.PackagesFileName);
        await File.WriteAllTextAsync(
            packagesFile,
            """
            <Project>
              <PropertyGroup>
                <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
              </PropertyGroup>
            </Project>
            """
        );
        await InitializeAsync("""<Project Sdk="Microsoft.NET.Sdk.Web"></Project>""", "VibeGrid");

        (await UpdateAsync("vibegrid")).Should().Be(0);

        QuickGridItems(_projectFile, "PackageReference")
            .Should()
            .ContainSingle()
            .Which.Attribute("Version")
            .Should()
            .BeNull("central package management rejects a Version on a PackageReference");
        QuickGridItems(packagesFile, "PackageVersion")
            .Should()
            .ContainSingle()
            .Which.Attribute("Version")!
            .Value.Should()
            .Be(ComponentPackages.VersionOf(QuickGrid));
    }

    [Theory]
    [InlineData("vibegrid")]
    [InlineData(null)]
    public async Task A_project_that_cannot_be_given_the_package_keeps_what_it_has(string? component)
    {
        await InitializeAsync(CentralProjectWithoutPackagesFile(""), "Button", "VibeGrid");
        var before = await File.ReadAllBytesAsync(_projectFile);

        (await UpdateAsync(component)).Should().Be(1);

        (await File.ReadAllBytesAsync(_projectFile)).Should().Equal(before);
        (await File.ReadAllTextAsync(ComponentFile("VibeGrid"))).Should().Be(OldSource);
        (await File.ReadAllTextAsync(ComponentFile("Button"))).Should().Be(OldSource);
        _console
            .Output.Should()
            .Contain("Directory.Packages.props")
            .And.Contain(QuickGrid)
            .And.Contain("Nothing was updated.");
    }

    [Fact]
    public async Task A_reference_added_by_hand_as_that_message_asks_is_accepted()
    {
        // The versions are in a file the CLI cannot find. Refusing every later update of a
        // project that builds would leave no way forward.
        await InitializeAsync(
            CentralProjectWithoutPackagesFile(
                """<ItemGroup><PackageReference Include="Microsoft.AspNetCore.Components.QuickGrid" /></ItemGroup>"""
            ),
            "VibeGrid"
        );
        var before = await File.ReadAllBytesAsync(_projectFile);

        (await UpdateAsync("vibegrid")).Should().Be(0);

        (await File.ReadAllBytesAsync(_projectFile)).Should().Equal(before);
        (await File.ReadAllTextAsync(ComponentFile("VibeGrid"))).Should().NotBe(OldSource);
    }

    private const string PlainProject = """
        <Project Sdk="Microsoft.NET.Sdk.Web">
          <ItemGroup>
            <PackageReference Include="Microsoft.AspNetCore.Components.Web" Version="10.0.0" />
          </ItemGroup>
        </Project>
        """;

    private static string CentralProjectWithoutPackagesFile(string items) =>
        $"""
            <Project Sdk="Microsoft.NET.Sdk.Web">
              <PropertyGroup>
                <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
              </PropertyGroup>
              {items}
            </Project>
            """;

    private string ComponentFile(string name) =>
        Path.Combine(_root, "Components", $"{name}.razor");

    private async Task InitializeAsync(string project, params string[] installed)
    {
        await File.WriteAllTextAsync(_projectFile, project);
        await new ConfigService().SaveConfigAsync(
            _root,
            new VibeConfig
            {
                ProjectType = "Blazor WebAssembly",
                Theme = "light",
                ComponentsDirectory = "Components",
                CssVariables = true,
            }
        );
        Directory.CreateDirectory(Path.Combine(_root, "Components"));
        foreach (var name in installed)
        {
            await OlderInstall.WriteAsync(_root, ComponentFile(name), OldSource);
        }
    }

    private Task<int> UpdateAsync(string? component) =>
        new UpdateCommand().ExecuteAsync(
            new CommandContext([], new TestRemainingArguments(), "update", null),
            new UpdateCommand.Settings
            {
                Component = component,
                SkipPrompts = true,
                ProjectPath = _root,
            }
        );

    private static IReadOnlyList<XElement> QuickGridItems(string file, string itemName) =>
        XDocument
            .Load(file)
            .Descendants(itemName)
            .Where(item => item.Attribute("Include")?.Value == QuickGrid)
            .ToList();

    public void Dispose()
    {
        AnsiConsole.Console = _originalConsole;
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }
}

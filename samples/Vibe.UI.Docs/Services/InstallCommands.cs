namespace Vibe.UI.Docs.Services;

/// <summary>
/// The install instructions the site shows, kept in one place so the home page and the guides
/// cannot drift apart. The version is named because NuGet offers a pre-release only when asked.
/// </summary>
public static class InstallCommands
{
    public const string Version = "1.0.0-beta";

    /// <summary>Install the CLI, which copies components into a project.</summary>
    public const string Cli = "dotnet tool install -g Vibe.UI.CLI --version " + Version;

    /// <summary>Reference the component library instead of copying components.</summary>
    public const string Library = "dotnet add package Vibe.UI --version " + Version;
}

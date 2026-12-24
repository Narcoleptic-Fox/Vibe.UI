using Spectre.Console;

namespace Vibe.UI.CLI.Services;

/// <summary>
/// Gives a project the package references its copied components need. <c>vibe add</c> and
/// <c>vibe update</c> both go through it, so a component compiles whichever command brought it.
/// </summary>
public static class ComponentPackageInstaller
{
    /// <summary>
    /// Works out the references the named components need. Nothing is written, so a project that
    /// cannot be given one is refused before any component is copied. A name the registry does not
    /// know is the user's own component and needs nothing from here.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// A package is needed and there is no project file, or nowhere to put the version.
    /// </exception>
    public static IReadOnlyList<PackageReferencePlan> Plan(
        ComponentService componentService,
        IEnumerable<string> componentNames,
        string projectPath
    )
    {
        var needed = componentNames
            .Select(componentService.GetComponent)
            .OfType<Models.ComponentInfo>()
            .SelectMany(component =>
                (component.Packages ?? []).Select(packageId => (component.Name, PackageId: packageId))
            )
            .DistinctBy(need => need.PackageId, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (needed.Count == 0)
        {
            return [];
        }

        var projectFile = ProjectService.FindProjectFile(projectPath);
        if (projectFile is null || !File.Exists(projectFile))
        {
            throw new InvalidOperationException(
                $"No .csproj file found for {projectPath}. {needed[0].Name} needs a project to add "
                    + $"a reference to {string.Join(", ", needed.Select(need => need.PackageId))}."
            );
        }

        return needed
            .Select(need =>
                PackageReferenceEditor.Plan(
                    projectFile,
                    need.PackageId,
                    ComponentPackages.VersionOf(need.PackageId)
                )
            )
            .ToList();
    }

    /// <summary>Writes the references that are missing, and says which files were edited.</summary>
    public static async Task ApplyAsync(IEnumerable<PackageReferencePlan> packages)
    {
        foreach (var package in packages.Where(package => package.ChangesAnything))
        {
            await PackageReferenceEditor.ApplyAsync(package);
            AnsiConsole.MarkupLine(
                $"[green]✓[/] Added a reference to {package.PackageId} {package.Version} in "
                    + string.Join(", ", package.EditedFiles().Select(Path.GetFileName))
            );
        }
    }
}

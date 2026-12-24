using Spectre.Console;

namespace Vibe.UI.CLI.Services;

/// <summary>A component <c>vibe update</c> left as it was, and the edits that are why.</summary>
public sealed record SkippedComponent(string Name, ComponentEdits Edits);

/// <summary>Says which components <c>vibe update</c> skipped, why, and how they differ.</summary>
public static class SkippedComponentReport
{
    /// <summary>Lines of difference shown for a file unless all of them are asked for.</summary>
    public const int ShortDiffLines = 40;

    public static void Write(IReadOnlyList<SkippedComponent> skipped, bool wholeDiff)
    {
        foreach (var component in skipped)
        {
            WriteComponent(component, wholeDiff);
        }

        if (skipped.Count > 0)
        {
            AnsiConsole.MarkupLine(
                "\nTo replace a skipped component with this CLI's version, run "
                    + "[yellow]vibe update <component> --force[/]. Your version is copied to .vibe/backups first."
            );
        }
    }

    private static void WriteComponent(SkippedComponent component, bool wholeDiff)
    {
        var name = Markup.Escape(component.Name);
        var reason =
            !component.Edits.HasUpdate ? "you edited it, and this CLI has nothing newer"
            : component.Edits.Edited.Any(file => file.HasRecord) ? "you edited it, and this CLI has a different version"
            : "it differs from this CLI's version, and there is no record of whether you edited it";
        AnsiConsole.MarkupLine($"\n[yellow]Skipped {name}:[/] {reason}.");

        // Nothing is being missed, so the person's own edits are shown only when asked for.
        if (!component.Edits.HasUpdate && !wholeDiff)
        {
            return;
        }

        foreach (var file in component.Edits.Edited)
        {
            WriteDiff(component.Name, file, wholeDiff);
        }
    }

    private static void WriteDiff(string componentName, EditedFile file, bool wholeDiff)
    {
        var lines = LineDiff.Compare(file.Current, file.Offered);
        AnsiConsole.MarkupLine(
            $"  {Markup.Escape(file.Path)}  [red]- your file[/]  [green]+ this CLI's version[/]"
        );

        var shown = wholeDiff ? lines.Count : Math.Min(lines.Count, ShortDiffLines);
        foreach (var line in lines.Take(shown))
        {
            var text = Markup.Escape(line.Text);
            AnsiConsole.MarkupLine(
                line.Kind switch
                {
                    DiffLineKind.Removed => $"  [red]- {text}[/]",
                    DiffLineKind.Added => $"  [green]+ {text}[/]",
                    _ => $"  [grey]  {text}[/]",
                }
            );
        }

        if (shown < lines.Count)
        {
            AnsiConsole.MarkupLine(
                $"  {lines.Count - shown} more lines: [yellow]vibe update {Markup.Escape(componentName.ToLowerInvariant())} --diff[/]"
            );
        }
    }
}

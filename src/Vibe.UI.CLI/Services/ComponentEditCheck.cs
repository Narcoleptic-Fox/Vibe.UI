namespace Vibe.UI.CLI.Services;

/// <summary>One file of a component, as this CLI would write it.</summary>
/// <param name="Path">Where it goes, relative to the project.</param>
/// <param name="Content">Its text.</param>
public sealed record ComponentFile(string Path, string Content);

/// <summary>A copied file that updating would lose changes from.</summary>
/// <param name="Path">The file, relative to the project.</param>
/// <param name="Current">What the project has.</param>
/// <param name="Offered">What this CLI would write.</param>
/// <param name="HasRecord">
/// Whether the CLI recorded what it wrote. Without a record the file differs from this version,
/// and whether that is an edit or only age cannot be told, so it is treated as an edit.
/// </param>
public sealed record EditedFile(string Path, string Current, string Offered, bool HasRecord);

/// <summary>What was found in a component's files.</summary>
/// <param name="Edited">The files updating would lose changes from; none when it is safe.</param>
/// <param name="HasUpdate">
/// Whether this CLI's version of any of the files, edited or not, differs from the one installed.
/// </param>
public sealed record ComponentEdits(IReadOnlyList<EditedFile> Edited, bool HasUpdate);

/// <summary>
/// Finds the changes a person made to a copied component, by comparing its files with the hashes
/// recorded when they were written.
/// </summary>
public static class ComponentEditCheck
{
    /// <summary>Compares <paramref name="files"/> with what the project has. Nothing is written.</summary>
    public static async Task<ComponentEdits> FindAsync(
        string projectPath,
        IEnumerable<ComponentFile> files
    )
    {
        var detector = new FileChangeDetector(projectPath);
        var edited = new List<EditedFile>();
        var hasUpdate = false;
        foreach (var file in files)
        {
            var target = System.IO.Path.Combine(projectPath, file.Path);
            if (!File.Exists(target))
            {
                hasUpdate = true;
                continue;
            }

            var current = await File.ReadAllTextAsync(target);
            if (FileChangeDetector.SameText(current, file.Content))
            {
                continue;
            }

            var recorded = await detector.GetStoredHashAsync(file.Path);
            hasUpdate |= recorded is null || !FileChangeDetector.Matches(file.Content, recorded);
            if (recorded is null || !FileChangeDetector.Matches(current, recorded))
            {
                edited.Add(new EditedFile(file.Path, current, file.Content, recorded is not null));
            }
        }

        return new ComponentEdits(edited, hasUpdate);
    }
}

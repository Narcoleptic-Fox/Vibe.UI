using Vibe.UI.CLI.Services;

namespace Vibe.UI.CLI.Tests.Helpers;

/// <summary>Puts a component file in a project as an older CLI left it: written, and recorded.</summary>
public static class OlderInstall
{
    public static async Task WriteAsync(string projectPath, string file, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllTextAsync(file, content);
        await new FileChangeDetector(projectPath).SaveFileHashAsync(
            Path.GetRelativePath(projectPath, file),
            FileChangeDetector.ComputeFileHash(file)
        );
    }
}

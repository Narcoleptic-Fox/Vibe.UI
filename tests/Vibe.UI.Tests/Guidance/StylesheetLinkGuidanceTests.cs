using System.Text.RegularExpressions;
using Vibe.UI.Tests.Theme;

namespace Vibe.UI.Tests.Guidance;

/// <summary>
/// An app loads a library's scoped styles through its own bundle, <c>{App}.styles.css</c>, which
/// imports each library's bundle. A page that links <c>_content/Vibe.UI/Vibe.UI.bundle.scp.css</c>
/// itself loses QuickGrid's styles, or beside the app's bundle loads Vibe.UI's twice. The browser
/// tests catch it on the sample apps; this catches it in the guides people copy from.
/// </summary>
public partial class StylesheetLinkGuidanceTests
{
    [Fact]
    public void NoGuideOrHostPageLinksALibrarysScopedBundle()
    {
        string root = ThemeArtifacts.RepositoryRoot();

        string[] offenders =
        [
            .. GuidesAndHostPages(root)
                .SelectMany(path =>
                    File.ReadLines(path)
                        .Select((line, index) => (line, number: index + 1))
                        .Where(entry => LinkToALibraryBundle().IsMatch(entry.line))
                        .Select(entry => $"{Path.GetRelativePath(root, path)}:{entry.number}: {entry.line.Trim()}")
                ),
        ];

        offenders.ShouldBeEmpty(
            "Link the app's own {App}.styles.css instead; see docs/CSS-SETUP.md"
        );
    }

    private static IEnumerable<string> GuidesAndHostPages(string root)
    {
        yield return Path.Combine(root, "README.md");

        foreach (string path in Directory.EnumerateFiles(Path.Combine(root, "docs"), "*.md", SearchOption.AllDirectories))
            yield return path;

        foreach (string path in Directory.EnumerateFiles(Path.Combine(root, "src"), "README*.md", SearchOption.AllDirectories))
        {
            if (!IsBuildOutput(path))
                yield return path;
        }

        foreach (string path in Directory.EnumerateFiles(Path.Combine(root, "samples"), "*.*", SearchOption.AllDirectories))
        {
            string name = Path.GetFileName(path);
            if (!IsBuildOutput(path) && (name == "index.html" || name == "App.razor"))
                yield return path;
        }
    }

    private static bool IsBuildOutput(string path) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(part => part is "bin" or "obj" or "node_modules");

    [GeneratedRegex(@"<link\b[^>]*\.bundle\.scp\.css", RegexOptions.IgnoreCase)]
    private static partial Regex LinkToALibraryBundle();
}

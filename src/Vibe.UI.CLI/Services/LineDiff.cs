namespace Vibe.UI.CLI.Services;

public enum DiffLineKind
{
    /// <summary>In both texts.</summary>
    Same,

    /// <summary>Only in the first text.</summary>
    Removed,

    /// <summary>Only in the second text.</summary>
    Added,

    /// <summary>Stands for unchanged lines that were left out.</summary>
    Gap,
}

public sealed record DiffLine(DiffLineKind Kind, string Text);

/// <summary>A line-by-line comparison of two texts, for showing a person what differs.</summary>
public static class LineDiff
{
    private const int ContextLines = 2;

    /// <summary>
    /// The changed lines with a little of what surrounds them. Line endings are not compared.
    /// </summary>
    public static IReadOnlyList<DiffLine> Compare(string before, string after) =>
        WithoutDistantLines(AllLines(Split(before), Split(after)));

    private static string[] Split(string text) => text.ReplaceLineEndings("\n").Split('\n');

    // Longest common subsequence. A component is at most some hundreds of lines, so the table
    // stays small.
    private static List<DiffLine> AllLines(string[] before, string[] after)
    {
        var common = new int[before.Length + 1, after.Length + 1];
        for (var i = before.Length - 1; i >= 0; i--)
        {
            for (var j = after.Length - 1; j >= 0; j--)
            {
                common[i, j] =
                    before[i] == after[j]
                        ? common[i + 1, j + 1] + 1
                        : Math.Max(common[i + 1, j], common[i, j + 1]);
            }
        }

        var lines = new List<DiffLine>();
        int x = 0,
            y = 0;
        while (x < before.Length || y < after.Length)
        {
            if (x < before.Length && y < after.Length && before[x] == after[y])
            {
                lines.Add(new DiffLine(DiffLineKind.Same, before[x]));
                x++;
                y++;
            }
            else if (y == after.Length || (x < before.Length && common[x + 1, y] >= common[x, y + 1]))
            {
                lines.Add(new DiffLine(DiffLineKind.Removed, before[x++]));
            }
            else
            {
                lines.Add(new DiffLine(DiffLineKind.Added, after[y++]));
            }
        }

        return lines;
    }

    private static List<DiffLine> WithoutDistantLines(List<DiffLine> lines)
    {
        var keep = new bool[lines.Count];
        for (var index = 0; index < lines.Count; index++)
        {
            if (lines[index].Kind == DiffLineKind.Same)
            {
                continue;
            }

            var last = Math.Min(lines.Count - 1, index + ContextLines);
            for (var near = Math.Max(0, index - ContextLines); near <= last; near++)
            {
                keep[near] = true;
            }
        }

        var result = new List<DiffLine>();
        for (var index = 0; index < lines.Count; index++)
        {
            if (keep[index])
            {
                result.Add(lines[index]);
            }
            else if (result.Count > 0 && result[^1].Kind != DiffLineKind.Gap)
            {
                result.Add(new DiffLine(DiffLineKind.Gap, "..."));
            }
        }

        if (result.Count > 0 && result[^1].Kind == DiffLineKind.Gap)
        {
            result.RemoveAt(result.Count - 1);
        }

        return result;
    }
}

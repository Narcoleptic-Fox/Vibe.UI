using Markdig;
using Markdig.Renderers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Vibe.UI.Docs.Services;

/// <summary>
/// The repository's CHANGELOG.md, compiled into the site and split into one part per version.
/// </summary>
public static class Changelog
{
    private const string RepositoryFiles = "https://github.com/Narcoleptic-Fox/Vibe.UI/blob/main/";

    /// <summary>The versions in the order the changelog lists them, newest first.</summary>
    public static IReadOnlyList<ChangelogVersion> Versions { get; } = Parse(Read());

    /// <summary>
    /// Splits a changelog at its second-level headings. What stands before the first one describes
    /// the file itself and is left out.
    /// </summary>
    public static IReadOnlyList<ChangelogVersion> Parse(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder().DisableHtml().Build();
        var document = Markdown.Parse(markdown, pipeline);

        // Links in the file are relative to the repository, which the site doesn't serve.
        foreach (var link in document.Descendants<LinkInline>())
        {
            if (link.Url is { } url && !url.StartsWith('#') && !Uri.TryCreate(url, UriKind.Absolute, out _))
            {
                link.Url = RepositoryFiles + url;
            }
        }

        var versions = new List<ChangelogVersion>();
        string? title = null;
        var html = new StringWriter();
        var renderer = new HtmlRenderer(html);
        pipeline.Setup(renderer);

        foreach (var block in document)
        {
            if (block is HeadingBlock { Level: 2 } heading)
            {
                Finish();
                title = markdown.Substring(heading.Span.Start, heading.Span.Length).TrimStart('#').Trim();
            }
            else if (title is not null)
            {
                renderer.Render(block);
            }
        }

        Finish();
        return versions;

        void Finish()
        {
            if (title is not null)
            {
                versions.Add(new(title, html.ToString()));
            }

            html.GetStringBuilder().Clear();
        }
    }

    private static string Read()
    {
        using var stream =
            typeof(Changelog).Assembly.GetManifestResourceStream("CHANGELOG.md")
            ?? throw new InvalidOperationException("CHANGELOG.md is not compiled into the docs site.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

/// <param name="Title">The version's heading, such as "Unreleased" or "1.0.0".</param>
/// <param name="Html">Its changes. Empty when nothing is listed yet.</param>
public sealed record ChangelogVersion(string Title, string Html);

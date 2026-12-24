using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>The What's new page, which shows the repository's CHANGELOG.md.</summary>
[Trait("Category", TestCategories.Functional)]
public class WhatsNewPageTests : E2ETestBase
{
    [Fact]
    public async Task ThePageShowsEveryVersionAndEntryOfTheChangelog()
    {
        var changelog = await File.ReadAllTextAsync(
            Path.Combine(OwnedServer.RepositoryRoot(), "CHANGELOG.md")
        );
        var versions = Regex.Matches(changelog, @"^## (.+?)\r?$", RegexOptions.Multiline);
        var entries = Regex.Matches(changelog, "^ *- ", RegexOptions.Multiline);

        await NavigateAndWaitForBlazorAsync("/whats-new");
        await Page.GetByRole(AriaRole.Heading, new() { Level = 1, Name = "What's new" }).WaitForAsync();

        (await Page.Locator("main section > h2").AllTextContentsAsync()).ShouldBe(
            versions.Select(match => match.Groups[1].Value)
        );
        (await Page.Locator("main section li").CountAsync()).ShouldBe(entries.Count);
    }

    [Fact]
    public async Task LinksToRepositoryFilesLeadToGitHub()
    {
        await NavigateAndWaitForBlazorAsync("/whats-new");

        var link = Page.Locator("main section a[href*='UPGRADING.md']").First;
        (await link.GetAttributeAsync("href")).ShouldBe(
            "https://github.com/Narcoleptic-Fox/Vibe.UI/blob/main/docs/UPGRADING.md"
        );
    }
}

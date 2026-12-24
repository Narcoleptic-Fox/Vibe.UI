using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// The version selector that scripts/docs-site adds to the published site. The local site doesn't
/// have it, so these tests add it to the page the way assemble.mjs does, with the same files.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public class DocsVersionSelectorTests : E2ETestBase
{
    private static readonly string Scripts = Path.Combine(
        OwnedServer.RepositoryRoot(),
        "scripts",
        "docs-site"
    );

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        await Page.RouteAsync(
            "**/docs-versions.*",
            route =>
                route.FulfillAsync(
                    new() { Path = Path.Combine(Scripts, Path.GetFileName(new Uri(route.Request.Url).LocalPath)) }
                )
        );
        await Page.RouteAsync(
            "**/*",
            async route =>
            {
                if (route.Request.ResourceType != "document")
                {
                    await route.FallbackAsync();
                    return;
                }

                var current = new Uri(route.Request.Url).LocalPath.StartsWith("/next/") ? "next" : "2.0.0";
                var response = await route.FetchAsync();
                var html = await response.TextAsync();
                await route.FulfillAsync(
                    new()
                    {
                        Response = response,
                        Body = html.Replace(
                            "</head>",
                            $$"""
                            <link rel="stylesheet" href="/docs-versions.css" />
                            <script type="application/json" id="docs-versions">
                            {"root":"/","current":"{{current}}","versions":[
                              {"id":"next","path":"next/","kind":"next"},
                              {"id":"2.0.0","path":"","kind":"latest"},
                              {"id":"1.0.0","path":"1.0.0/","kind":"other"}]}
                            </script>
                            <script src="/docs-versions.js"></script>
                            </head>
                            """
                        ),
                    }
                );
            }
        );
    }

    private ILocator HeaderSelector => Page.Locator("header .docs-version");

    [Fact]
    public async Task TheHeaderSelectorFollowsTheReaderFromPageToPage()
    {
        await NavigateAndWaitForBlazorAsync("/components");
        await Page.Locator("main a[href$='components/button']").First.ClickAsync();
        await Page.WaitForURLAsync("**/components/button");

        // Read in the same step as the click: the links must be right as soon as the list opens.
        var older = await HeaderSelector.EvaluateAsync<string>(
            """
            selector => {
                selector.querySelector("summary").click();
                return selector.querySelector("li:last-child a").getAttribute("href");
            }
            """
        );
        older.ShouldBe("/1.0.0/?docs-path=components%2Fbutton");
        (await HeaderSelector.Locator("[aria-current]").TextContentAsync()).ShouldBe("2.0.0 Latest");
    }

    [Fact]
    public async Task ChoosingNextOpensTheSamePageThereWithTheUnreleasedNotice()
    {
        await NavigateAndWaitForBlazorAsync("/components/button");
        (await Page.Locator(".docs-version-bar").IsVisibleAsync()).ShouldBeFalse();

        await HeaderSelector.Locator("summary").ClickAsync();
        await HeaderSelector.GetByRole(AriaRole.Link, new() { Name = "Next" }).ClickAsync();

        await Page.WaitForURLAsync(new Regex("/next/components/button$"));
        var notice = Page.Locator(".docs-version-bar p");
        await notice.WaitForAsync();
        (await notice.TextContentAsync())!.ShouldContain("aren't released yet");
        (await notice.Locator("a").First.GetAttributeAsync("href")).ShouldBe("/next/whats-new");
        (await notice.Locator("a").Last.GetAttributeAsync("href")).ShouldBe("/");
    }

    [Fact]
    public async Task ANarrowScreenHasTheSelectorAboveTheHeader()
    {
        await Page.SetViewportSizeAsync(390, 800);
        await NavigateAndWaitForBlazorAsync("/");

        await Page.Locator(".docs-version-bar .docs-version").WaitForAsync();
        (await HeaderSelector.IsVisibleAsync()).ShouldBeFalse();
    }
}

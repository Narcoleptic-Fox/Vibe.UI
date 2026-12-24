using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// B4.1 on the docs site, which is WebAssembly: a link given a <c>Match</c> marks itself as the
/// current page, is styled as such, and is right when the page is reached by a navigation done
/// in place and not only by loading it.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public class LinkCurrentPageTests : E2ETestBase
{
    private ILocator Section => Page.GetByTestId("link-current-section");

    private ILocator This => Page.GetByTestId("link-current-this");

    private ILocator Other => Page.GetByTestId("link-current-other");

    private static Task<string> BackgroundOfAsync(ILocator link) =>
        link.EvaluateAsync<string>("e => getComputedStyle(e).backgroundColor");

    private async Task ExpectTheLinkPagesMarksAsync()
    {
        await Assertions.Expect(This).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(Section).ToHaveAttributeAsync("aria-current", "page");
        (await Other.GetAttributeAsync("aria-current")).ShouldBeNull();

        // The mark is also drawn. The anchor is the link's own and carries its styles: one that
        // Blazor's NavLink had written would be marked and look like nothing.
        const string none = "rgba(0, 0, 0, 0)";
        (await BackgroundOfAsync(This)).ShouldNotBe(none);
        (await BackgroundOfAsync(Section)).ShouldNotBe(none);
        (await BackgroundOfAsync(Other)).ShouldBe(none);
        (await This.EvaluateAsync<string>("e => getComputedStyle(e).display")).ShouldBe("flex");
    }

    [Fact]
    public async Task ALinkMarksAndDrawsTheCurrentPageWhenThePageIsLoaded()
    {
        await NavigateAndWaitForBlazorAsync("/components/link");

        await ExpectTheLinkPagesMarksAsync();
    }

    [Fact]
    public async Task ALinkIsRightAfterANavigationDoneInPlaceAndItsOwnClickIsOne()
    {
        await NavigateAndWaitForBlazorAsync("/components/button");
        await Page.EvaluateAsync("() => { window.__sameDocument = true; }");

        // Into the page by the site's own navigation, with no page load.
        await Page.Locator("a.docs-nav-link[href='components/link']:visible").First.ClickAsync();
        await Page.ShouldComeToAsync(new Regex("/components/link$"));
        await ExpectTheLinkPagesMarksAsync();

        // And out of it by one of the links themselves.
        await Other.ClickAsync();
        await Page.ShouldComeToAsync(new Regex("/components/button$"));

        (await Page.EvaluateAsync<bool>("() => window.__sameDocument === true")).ShouldBeTrue(
            "the page was loaded again, so this did not test a navigation done in place");
    }
}

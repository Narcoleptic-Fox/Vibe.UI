using Microsoft.Playwright;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>The PropertyValue page's preview in a real browser, over an init-only record.</summary>
[Trait("Category", TestCategories.Functional)]
public class PropertyValuePageTests : E2ETestBase
{
    [Fact]
    public async Task EachLineShowsTheLabelAndTheValueOfItsProperty()
    {
        await NavigateAndWaitForBlazorAsync("/components/propertyvalue");

        await ShouldShowAsync("pv-name", "Name", "Label printer");
        await ShouldShowAsync("pv-owner", "Owner", "—");
        await ShouldShowAsync("pv-active", "Status", "Active");
        await ShouldShowAsync("pv-condition", "Condition", "Lightly used");
        await ShouldShowAsync("pv-created", "Created", "11/30/2026");
        await Assertions.Expect(Page.Locator("#pv-price dd")).ToContainTextAsync("EUR");
    }

    [Fact]
    public async Task TextKeepsItsLineBreaks()
    {
        await NavigateAndWaitForBlazorAsync("/components/propertyvalue");

        // The scoped rule has to reach the element: without it both lines run together.
        await Assertions.Expect(Page.Locator("#pv-description dd")).ToHaveCSSAsync("white-space", "pre-line");
    }

    private async Task ShouldShowAsync(string id, string label, string value)
    {
        await Assertions.Expect(Page.Locator($"#{id} dt")).ToHaveTextAsync(label);
        await Assertions.Expect(Page.Locator($"#{id} dd")).ToHaveTextAsync(value);
    }
}

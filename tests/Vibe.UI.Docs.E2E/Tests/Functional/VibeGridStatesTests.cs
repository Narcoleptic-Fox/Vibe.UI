using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// What the grid looks like without rows, in a real browser. QuickGrid pads a page with blank
/// rows, and whether those are a skeleton, are gone or are left as a hole is the stylesheet's
/// doing, which the component tests do not apply.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public class VibeGridStatesTests : E2ETestBase
{
    private ILocator Demo => Page.GetByTestId("grid-states");

    private ILocator Rows => Demo.Locator("tbody tr[aria-rowindex]");

    private ILocator BlankRows => Demo.Locator("tbody tr:not([aria-rowindex])");

    private ILocator Message => Demo.Locator(".vibe-grid-message");

    private Task PressAsync(string name) =>
        Demo.GetByRole(AriaRole.Button, new() { Name = name, Exact = true }).ClickAsync();

    private async Task OpenAsync()
    {
        await NavigateAndWaitForBlazorAsync("/components/vibegrid");
        await Assertions.Expect(Rows).ToHaveCountAsync(3);
    }

    [Fact]
    public async Task AnEmptyAnswerPutsTheMessageDirectlyUnderTheHeader()
    {
        await OpenAsync();

        await PressAsync("No rows");

        await Assertions.Expect(Message).ToHaveTextAsync("No results.");
        await Assertions.Expect(BlankRows.First).ToBeHiddenAsync();
        var header = (await Demo.Locator("thead").BoundingBoxAsync()).ShouldNotBeNull();
        var message = (await Message.BoundingBoxAsync()).ShouldNotBeNull();
        message.Y.ShouldBe(header.Y + header.Height, 2.0);
    }

    [Fact]
    public async Task AFailureCanBeTriedAgainAndShowsASkeletonMeanwhile()
    {
        await OpenAsync();
        await PressAsync("Fail once");
        await Assertions.Expect(Message).ToContainTextAsync("The rows could not be loaded.");
        await Assertions.Expect(BlankRows.First).ToBeHiddenAsync();

        await PressAsync("Try again");

        await Assertions.Expect(Demo.Locator("table.vibe-grid-skeleton")).ToHaveCountAsync(1);
        var bar = await BlankRows
            .First.Locator("td")
            .First.EvaluateAsync<string[]>(
                """
                cell => {
                    const bar = getComputedStyle(cell, '::before');
                    return [bar.height, bar.backgroundColor, getComputedStyle(cell.closest('tbody')).opacity];
                }
                """
            );
        bar[0].ShouldBe("16px");
        bar[1].ShouldNotBe("rgba(0, 0, 0, 0)");
        bar[2].ShouldBe("1");

        // The button is gone. Focus is on the table and not back at the top of the page.
        (
            await Demo.Locator(".vibe-grid-scroll").EvaluateAsync<bool>("e => document.activeElement === e")
        ).ShouldBeTrue();

        await Assertions.Expect(Rows).ToHaveCountAsync(3);
        await Assertions.Expect(Message).ToHaveCountAsync(0);
    }
}

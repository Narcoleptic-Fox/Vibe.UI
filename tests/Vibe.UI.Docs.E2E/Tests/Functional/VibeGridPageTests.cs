using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// The VibeGrid page's preview in a real browser, in WebAssembly. The page counts every call to
/// its provider and prints the count, so "one request for each page shown" is read off the page.
/// What a stylesheet does to QuickGrid's markup can only be seen here: the component tests read
/// the stylesheet, they do not apply it.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public class VibeGridPageTests : E2ETestBase
{
    private const string Route = "/components/vibegrid";

    private ILocator Requests => Page.GetByTestId("grid-requests");

    private ILocator DataRows => Page.Locator("[data-testid='grid-preview'] .vibe-grid tbody tr[aria-rowindex]");

    private ILocator FirstCell => DataRows.First.Locator("td").First;

    private ILocator Header(string title) =>
        Page.Locator("[data-testid='grid-preview'] .vibe-grid thead button.col-title", new() { HasTextString = title });

    private async Task OpenAsync()
    {
        await NavigateAndWaitForBlazorAsync(Route);
        await Assertions.Expect(DataRows).ToHaveCountAsync(10);
    }

    [Fact]
    public async Task LoadingThePageAsksTheProviderOnce()
    {
        await OpenAsync();

        await Assertions.Expect(FirstCell).ToHaveTextAsync("Part 001");
        await Assertions.Expect(Requests).ToHaveTextAsync("Requests to the provider: 1");
    }

    [Fact]
    public async Task APageChangeASortAndAFilterEachAskOnce()
    {
        await OpenAsync();

        await Page.Locator("[data-testid='grid-preview'] .vibe-grid-pager").GetByText("2", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(FirstCell).ToHaveTextAsync("Part 011");
        await Assertions.Expect(Requests).ToHaveTextAsync("Requests to the provider: 2");

        await Header("Stock").ClickAsync();
        await Assertions.Expect(Requests).ToHaveTextAsync("Requests to the provider: 3");
        await Assertions
            .Expect(Page.Locator("[data-testid='grid-preview'] .vibe-grid thead th", new() { HasTextString = "Stock" }))
            .ToHaveAttributeAsync("aria-sort", "ascending");

        // "Part 09" matches 090 to 095. The count is read after typing and again after leaving
        // the field, because a text field reports its value at both moments.
        var filter = Page.Locator("#grid-filter");
        await filter.FillAsync("Part 09");
        await Assertions.Expect(DataRows).ToHaveCountAsync(6);
        await Assertions.Expect(Requests).ToHaveTextAsync("Requests to the provider: 4");
        await filter.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(500);
        await Assertions.Expect(Requests).ToHaveTextAsync("Requests to the provider: 4");

        // Six rows are one page: the paginator has nothing to offer and is not drawn.
        await Assertions.Expect(Page.Locator("[data-testid='grid-preview'] .vibe-grid-pager")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task TheThemeIsAppliedToQuickGridsOwnMarkup()
    {
        await OpenAsync();

        var style = await Page.EvaluateAsync<string[]>(
            """
            () => {
                const grid = document.querySelector('.vibe-grid');
                const table = grid.querySelector('table.quickgrid');
                const headers = [...table.querySelectorAll('thead th')];
                const stockHeader = headers.find(th => th.textContent.includes('Stock'));
                const nameCell = table.querySelector('tbody tr[aria-rowindex] td:nth-child(1)');
                const stockCell = table.querySelector('tbody tr[aria-rowindex] td:nth-child(2)');
                const css = element => getComputedStyle(element);
                return [
                    table.getAttribute('theme'),
                    css(nameCell).paddingLeft,
                    css(nameCell).borderBottomStyle,
                    css(nameCell).textAlign,
                    css(stockCell).textAlign,
                    css(stockHeader).textAlign,
                    String(Math.round(table.getBoundingClientRect().width) === Math.round(grid.getBoundingClientRect().width)),
                ];
            }
            """
        );

        style[0].ShouldBe("vibe");
        // 0.75rem: the rule reached a cell that belongs to QuickGrid, not to VibeGrid.
        style[1].ShouldBe("12px");
        style[2].ShouldBe("solid");
        // A column's Align: these rules are in QuickGrid's default theme, which this theme replaces.
        style[3].ShouldBe("left");
        style[4].ShouldBe("right");
        style[5].ShouldBe("right");
        style[6].ShouldBe("true", "the table fills the grid");
    }

    // QuickGrid's own stylesheet is not a theme: it makes a header cell the containing block
    // of the column options popup and the resize handle, which it positions absolutely, and
    // keeps room for an unsorted column's sort arrow. It reaches the page only through the
    // app's bundle, {App}.styles.css, which imports it. A page that links Vibe.UI's bundle by
    // itself loads none of it, and the header cell stays position: static.
    [Fact]
    public async Task QuickGridsOwnStylesheetIsLoaded()
    {
        await OpenAsync();

        var position = await Page.EvaluateAsync<string>(
            "() => getComputedStyle(document.querySelector('.vibe-grid table.quickgrid thead th')).position"
        );

        position.ShouldBe("relative", "QuickGrid's stylesheet makes a header cell the containing block");
    }

    // See ScopedStylesheets: linking a library's bundle by hand loses QuickGrid's or loads
    // Vibe.UI's twice.
    [Fact]
    public async Task EachScopedStylesheetIsLoadedOnce()
    {
        await OpenAsync();

        await ScopedStylesheets.ShouldEachBeLoadedOnceAsync(Page);
    }

    [Fact]
    public async Task TheSortArrowIsDrawnInTheTextColourAndTurnsOverForDescending()
    {
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });
        await OpenAsync();

        const string read = """
            () => {
                const indicator = document.querySelector('.vibe-grid .col-sort-asc .sort-indicator, .vibe-grid .col-sort-desc .sort-indicator');
                if (!indicator) return null;
                const css = getComputedStyle(indicator);
                const box = indicator.getBoundingClientRect();
                return [
                    css.backgroundColor,
                    css.color,
                    css.maskImage || css.webkitMaskImage || '',
                    String(Math.round(box.width)),
                    String(Math.round(box.height)),
                    css.transform,
                    (() => {
                        const text = indicator.parentElement.querySelector('.col-title-text').getBoundingClientRect();
                        const middle = box.top + box.height / 2;
                        return String(box.left >= text.right - 1 && middle > text.top && middle < text.bottom);
                    })(),
                    getComputedStyle(indicator.closest('.col-title')).cursor,
                    getComputedStyle(indicator.closest('.col-title')).borderTopWidth,
                ];
            }
            """;

        await Header("Name").ClickAsync();
        await Assertions
            .Expect(Page.Locator("[data-testid='grid-preview'] .vibe-grid thead th", new() { HasTextString = "Name" }))
            .ToHaveAttributeAsync("aria-sort", "ascending");
        var ascending = await Page.EvaluateAsync<string[]>(read);

        await Header("Name").ClickAsync();
        await Assertions
            .Expect(Page.Locator("[data-testid='grid-preview'] .vibe-grid thead th", new() { HasTextString = "Name" }))
            .ToHaveAttributeAsync("aria-sort", "descending");
        var descending = await Page.EvaluateAsync<string[]>(read);

        ascending.ShouldNotBeNull();
        descending.ShouldNotBeNull();

        // QuickGrid's default theme draws the arrow, and this theme replaces it. So the arrow is
        // the theme's to draw: a shape, with a size, filled with the text colour.
        ascending[0].ShouldBe(ascending[1]);
        ascending[0].ShouldNotBe("rgb(0, 0, 0)");
        ascending[2].ShouldContain("svg");
        int.Parse(ascending[3]).ShouldBeGreaterThan(4);
        int.Parse(ascending[4]).ShouldBeGreaterThan(4);

        // Beside the title, not under it, and the title is a plain thing to click.
        ascending[6].ShouldBe("true", "the arrow sits on the title's line, after it");
        ascending[7].ShouldBe("pointer");
        ascending[8].ShouldBe("0px");

        // And the two directions do not look the same.
        descending[5].ShouldNotBe(ascending[5], "descending must not draw the same arrow as ascending");
    }

    [Fact]
    public async Task ColumnsTakeTheirTitlesAndFormatsFromTheModel()
    {
        await OpenAsync();

        var grid = Page.Locator("[data-testid='grid-metadata'] .vibe-grid");
        var titles = grid.Locator("thead th");
        var rows = grid.Locator("tbody tr[aria-rowindex]");

        // From an attribute, from the property's name, and from the name again.
        await Assertions.Expect(titles).ToHaveTextAsync(new[] { "Order number", "Shipped on", "Weight" });

        await Assertions.Expect(rows).ToHaveCountAsync(3);
        await Assertions.Expect(rows.Nth(0).Locator("td")).ToHaveTextAsync(new[] { "A-1041", "2026-03-09", "042 g" });
        // A missing weight shows nothing, not " g".
        await Assertions.Expect(rows.Nth(2).Locator("td")).ToHaveTextAsync(new[] { "A-1043", "2026-03-12", "" });
    }

    [Fact]
    public async Task AClickAnywhereOnALinkedRowOpensThatRow()
    {
        await OpenAsync();

        var grid = Page.Locator("[data-testid='grid-links'] .vibe-grid");
        var second = grid.Locator("tbody tr[aria-rowindex]").Nth(1);
        await Assertions.Expect(second.Locator("a.vibe-grid-row-link")).ToHaveTextAsync("A-1042");

        // On the date cell, by position: the link is over it, which is the feature.
        await second.ScrollIntoViewIfNeededAsync();
        var box = (await second.Locator("td").Nth(2).BoundingBoxAsync()).ShouldNotBeNull();
        await Page.Mouse.ClickAsync(box.X + (box.Width / 2), box.Y + (box.Height / 2));

        await Assertions.Expect(Page.GetByTestId("grid-opened")).ToHaveTextAsync("Opened: A-1042");
        Page.Url.ShouldEndWith("components/vibegrid?opened=A-1042");
    }

    [Fact]
    public async Task ACheckboxAndAMenuInALinkedRowKeepTheirPlacesAndTheirClicks()
    {
        await OpenAsync();

        var grid = Page.Locator("[data-testid='grid-links'] .vibe-grid");
        var second = grid.Locator("tbody tr[aria-rowindex]").Nth(1);
        var state = Page.GetByTestId("grid-row-state");
        var opened = Page.GetByTestId("grid-opened");
        await second.ScrollIntoViewIfNeededAsync();

        // The grid lifts controls in a linked row above the link. It must not move the ones a
        // component has placed on purpose: a checkbox's hidden input is absolute, and so is a
        // menu's panel. Lifted with a rule that outweighed theirs, both would be put back in
        // the flow.
        var input = second.Locator("input[type='checkbox']");
        (await input.EvaluateAsync<string>("e => getComputedStyle(e).position")).ShouldBe("absolute");

        // Clicked at a point, as a person does: on the box the checkbox draws.
        var checkbox = (await second.Locator(".vibe-checkbox-control").BoundingBoxAsync()).ShouldNotBeNull();
        await Page.Mouse.ClickAsync(checkbox.X + (checkbox.Width / 2), checkbox.Y + (checkbox.Height / 2));
        await Assertions.Expect(state).ToHaveTextAsync("Picked: 1. Last action: none.");
        await Assertions.Expect(opened).ToHaveTextAsync("Opened: nothing yet");

        var trigger = (await second.Locator("button.dropdown-trigger").BoundingBoxAsync()).ShouldNotBeNull();
        await Page.Mouse.ClickAsync(trigger.X + (trigger.Width / 2), trigger.Y + (trigger.Height / 2));
        var panel = second.Locator(".dropdown-content");
        await Assertions.Expect(panel).ToBeVisibleAsync();
        var placed = await panel.EvaluateAsync<string[]>(
            "e => [getComputedStyle(e).position, getComputedStyle(e).zIndex]");
        placed[0].ShouldBe("absolute");
        placed[1].ShouldBe("50");

        // The panel hangs over the row below. Its item must get the click, not that row's link.
        var item = (await panel.GetByText("Hold").BoundingBoxAsync()).ShouldNotBeNull();
        await Page.Mouse.ClickAsync(item.X + (item.Width / 2), item.Y + (item.Height / 2));
        await Assertions.Expect(state).ToHaveTextAsync("Picked: 1. Last action: Held A-1042.");
        await Assertions.Expect(opened).ToHaveTextAsync("Opened: nothing yet");
    }

    [Fact]
    public async Task AMenuOnTheLastRowOfAFullTableOpensWholeAndTakesItsClicks()
    {
        await OpenAsync();

        // This grid ends at its last row, with nothing under it for the menu to open over. A
        // box around the table that scrolled at this width would cut the menu off at the
        // table's edge, which is why the grid's box scrolls only on a narrow screen.
        var grid = Page.Locator("[data-testid='grid-links'] .vibe-grid");
        await Assertions.Expect(grid.Locator("tbody tr:not([aria-rowindex])")).ToHaveCountAsync(0);
        var last = grid.Locator("tbody tr[aria-rowindex]").Last;
        await last.ScrollIntoViewIfNeededAsync();

        await last.Locator("button.dropdown-trigger").ClickAsync();
        var item = last.Locator(".dropdown-content").GetByText("Cancel");
        await Assertions.Expect(item).ToBeVisibleAsync();

        // Below the table's own bottom edge, and still what a click there lands on.
        var table = (await grid.Locator("table").BoundingBoxAsync()).ShouldNotBeNull();
        var box = (await item.BoundingBoxAsync()).ShouldNotBeNull();
        (box.Y + box.Height).ShouldBeGreaterThan(table.Y + table.Height);
        (
            await item.EvaluateAsync<bool>(
                """
                e => {
                    const r = e.getBoundingClientRect();
                    const hit = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
                    return hit !== null && e.closest('[role=menuitem]').contains(hit);
                }
                """
            )
        ).ShouldBeTrue("the menu's last item is covered or cut off");

        await Page.Mouse.ClickAsync(box.X + (box.Width / 2), box.Y + (box.Height / 2));
        await Assertions
            .Expect(Page.GetByTestId("grid-row-state"))
            .ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Last action: Cancelled A-\\d+\\."));
    }

    [Fact]
    public async Task OnAPhoneAWideTableScrollsInsideTheGridAndTheKeyboardScrollsIt()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await NavigateAndWaitForBlazorAsync(Route);
        await Assertions.Expect(DataRows).ToHaveCountAsync(10);

        (
            await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth")
        ).ShouldBeLessThanOrEqualTo(390, "the page itself must not scroll sideways");

        // Five columns do not fit in a phone's width. The table is wider than its box, and it is
        // the box that scrolls. A page that fits only because the table was cut off would pass
        // the check above and fail this one.
        var box = Page.Locator("[data-testid='grid-links'] .vibe-grid-scroll");
        await box.ScrollIntoViewIfNeededAsync();
        var widths = await box.EvaluateAsync<int[]>("e => [e.scrollWidth, e.clientWidth]");
        widths[0].ShouldBeGreaterThan(widths[1]);

        // Reached with the keyboard, named, and scrolled with the keyboard.
        await Assertions.Expect(box).ToHaveAttributeAsync("tabindex", "0");
        await Assertions.Expect(box).ToHaveAttributeAsync("role", "group");
        await Assertions.Expect(box).ToHaveAttributeAsync("aria-label", "Shipments to open");
        await box.FocusAsync();
        (await box.EvaluateAsync<bool>("e => document.activeElement === e")).ShouldBeTrue();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.WaitForFunctionAsync(
            "() => document.querySelector(\"[data-testid='grid-links'] .vibe-grid-scroll\").scrollLeft > 0"
        );

        // The paginator has more buttons than fit on one line. They wrap inside the grid and
        // none runs off either side.
        var grid = (await Page.Locator("[data-testid='grid-preview'] .vibe-grid").BoundingBoxAsync()).ShouldNotBeNull();
        var buttons = Page.Locator("[data-testid='grid-preview'] .vibe-grid-pager .pagination-item");
        (await buttons.CountAsync()).ShouldBeGreaterThan(5);
        foreach (var button in await buttons.AllAsync())
        {
            var place = (await button.BoundingBoxAsync()).ShouldNotBeNull();
            place.X.ShouldBeGreaterThanOrEqualTo(grid.X - 0.5f);
            (place.X + place.Width).ShouldBeLessThanOrEqualTo(grid.X + grid.Width + 0.5f);
        }
    }
}

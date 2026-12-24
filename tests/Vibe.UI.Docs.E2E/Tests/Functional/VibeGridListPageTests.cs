using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// The grid with a toolbar, a page-size choice, a header that stays and columns the user can
/// resize, in a real browser. Where the header and the column edges are is the stylesheet's and
/// the script's doing, which the component tests do not run.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public class VibeGridListPageTests : E2ETestBase
{
    private ILocator Demo => Page.GetByTestId("grid-list");

    private ILocator Rows => Demo.Locator("tbody tr[aria-rowindex]");

    private ILocator Box => Demo.Locator(".vibe-grid-scroll");

    private ILocator Handle(string title) =>
        Demo.GetByRole(AriaRole.Separator, new() { Name = $"Resize {title}", Exact = true });

    private async Task OpenAsync()
    {
        await NavigateAndWaitForBlazorAsync("/components/vibegrid");
        await Assertions.Expect(Rows).ToHaveCountAsync(10);
        await Assertions.Expect(Demo.Locator(".vibe-grid-resizer")).ToHaveCountAsync(3);
        await Box.ScrollIntoViewIfNeededAsync();
    }

    private Task<double[]> WidthsAsync() =>
        Demo.Locator("thead")
            .EvaluateAsync<double[]>(
                "head => [...head.rows[0].cells].map(cell => cell.getBoundingClientRect().width)"
            );

    private async Task DragAsync(ILocator handle, float by, bool release = true)
    {
        var place = (await handle.BoundingBoxAsync()).ShouldNotBeNull();
        var x = place.X + (place.Width / 2);
        var y = place.Y + (place.Height / 2);
        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(x + by, y, new() { Steps = 5 });
        if (release)
        {
            await Page.Mouse.UpAsync();
        }
    }

    [Fact]
    public async Task TheHeaderStaysWhileTheRowsScrollAndANewPageStartsAtItsTop()
    {
        await OpenAsync();
        await Demo.Locator(".vibe-grid-page-size select").SelectOptionAsync("25");
        await Assertions.Expect(Rows).ToHaveCountAsync(25);

        await Box.EvaluateAsync("box => box.scrollTop = 300");

        var box = (await Box.BoundingBoxAsync()).ShouldNotBeNull();
        var header = (await Demo.Locator("thead").BoundingBoxAsync()).ShouldNotBeNull();
        header.Y.ShouldBe(box.Y, 1.5);
        // On top, and not only in place: the rows pass under it.
        (
            await Demo.Locator("thead th").First.EvaluateAsync<bool>(
                """
                cell => {
                    const r = cell.getBoundingClientRect();
                    return cell.contains(document.elementFromPoint(r.left + 20, r.top + r.height / 2));
                }
                """
            )
        ).ShouldBeTrue();

        // The handles are over the header that stayed, not where the header would have gone.
        var handle = (await Handle("Name").BoundingBoxAsync()).ShouldNotBeNull();
        handle.Y.ShouldBe(header.Y, 1.5);

        await Demo.Locator(".vibe-grid-pager").GetByText("2", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(Rows.First.Locator("td").First).ToHaveTextAsync("Part 026");
        await Page.WaitForFunctionAsync(
            "() => document.querySelector(\"[data-testid='grid-list'] .vibe-grid-scroll\").scrollTop === 0"
        );
    }

    [Fact]
    public async Task FocusInAFixedHeaderKeepsTheRowsPlaceAndFocusInARowIsNotUnderIt()
    {
        await OpenAsync();
        await Box.EvaluateAsync("box => box.scrollTop = box.scrollHeight");
        var place = await Box.EvaluateAsync<double>("box => box.scrollTop");
        place.ShouldBeGreaterThan(40);

        await Demo.Locator("thead button.col-title").First.EvaluateAsync("title => title.focus()");
        (await Box.EvaluateAsync<double>("box => box.scrollTop")).ShouldBe(place, 1.0);
        await Handle("Name").EvaluateAsync("handle => handle.focus()");
        (await Box.EvaluateAsync<double>("box => box.scrollTop")).ShouldBe(place, 1.0);

        // No cell of this grid takes focus, so the first is given something that does.
        var clear = await Rows.First.Locator("td").First.EvaluateAsync<bool>(
            """
            cell => {
                const button = document.createElement('button');
                button.textContent = 'x';
                cell.append(button);
                button.focus();
                const header = cell.closest('table').tHead.getBoundingClientRect();
                const top = button.getBoundingClientRect().top;
                button.remove();
                return top >= header.bottom;
            }
            """
        );
        clear.ShouldBeTrue("a control that has focus is under the header");
    }

    [Fact]
    public async Task DraggingAnEdgeChangesThatColumnAloneAndADoubleClickPutsItBack()
    {
        await OpenAsync();
        var before = await WidthsAsync();

        await DragAsync(Handle("Name"), 80);

        var after = await WidthsAsync();
        after[0].ShouldBe(before[0] + 80, 2.0);
        after[1].ShouldBe(before[1], 1.5);
        after[2].ShouldBe(before[2], 1.5);
        // The table is now wider than its box, and it is the box that scrolls.
        (await Box.EvaluateAsync<bool>("box => box.scrollWidth > box.clientWidth")).ShouldBeTrue();
        (
            await Page.EvaluateAsync<bool>(
                "() => document.documentElement.scrollWidth <= document.documentElement.clientWidth"
            )
        ).ShouldBeTrue("the page itself must not scroll sideways");

        // A width is the user's: rows that come later do not change it.
        await Demo.Locator("thead button.col-title").First.ClickAsync();
        await Demo.Locator("thead button.col-title").First.ClickAsync();
        await Assertions.Expect(Rows.First.Locator("td").First).ToHaveTextAsync("Part 095");
        (await WidthsAsync())[0].ShouldBe(after[0], 1.0);

        await Handle("Name").DblClickAsync();
        (await Box.EvaluateAsync<bool>("box => box.scrollWidth > box.clientWidth")).ShouldBeFalse();
        (await Demo.Locator("table").GetAttributeAsync("data-resized")).ShouldBeNull();
    }

    [Fact]
    public async Task TheKeyboardResizesAColumnAndSaysHowWideItIs()
    {
        await OpenAsync();
        var before = await WidthsAsync();
        var handle = Handle("Stock");

        await handle.FocusAsync();
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Page.Keyboard.PressAsync("ArrowLeft");

        var after = await WidthsAsync();
        after[1].ShouldBe(before[1] - 20, 1.5);
        after[0].ShouldBe(before[0], 1.5);
        var now = await handle.GetAttributeAsync("aria-valuenow");
        double.Parse(now.ShouldNotBeNull()).ShouldBe(after[1], 1.0);
        await Assertions.Expect(handle).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Home");
        (await WidthsAsync())[1].ShouldBe(48, 0.5);

        await Page.Keyboard.PressAsync("Enter");
        (await WidthsAsync())[1].ShouldBe(before[1], 1.5);
    }

    [Fact]
    public async Task EscapeDuringADragPutsTheWidthsBack()
    {
        await OpenAsync();
        await Handle("Name").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowLeft");
        var before = await WidthsAsync();

        await DragAsync(Handle("Name"), -120, release: false);
        (await WidthsAsync())[0].ShouldBe(before[0] - 120, 2.0);
        await Page.Keyboard.PressAsync("Escape");
        await Page.Mouse.UpAsync();

        (await WidthsAsync())[0].ShouldBe(before[0], 1.0);
    }

    [Fact]
    public async Task OnAPhoneTheToolbarAndThePagerFit()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await OpenAsync();

        (
            await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth")
        ).ShouldBeLessThanOrEqualTo(390, "the page itself must not scroll sideways");
        var grid = (await Demo.Locator(".vibe-grid").BoundingBoxAsync()).ShouldNotBeNull();
        var parts = Demo.Locator(".vibe-grid-toolbar > *, .vibe-grid-page-size, .vibe-grid-pager .pagination-item");
        foreach (var part in await parts.AllAsync())
        {
            var place = (await part.BoundingBoxAsync()).ShouldNotBeNull();
            place.X.ShouldBeGreaterThanOrEqualTo(grid.X - 0.5f);
            (place.X + place.Width).ShouldBeLessThanOrEqualTo(grid.X + grid.Width + 0.5f);
        }
    }
}

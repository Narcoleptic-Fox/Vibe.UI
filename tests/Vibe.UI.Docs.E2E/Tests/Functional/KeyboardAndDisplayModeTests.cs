using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// What only a real browser shows: where Tab and Escape take the user, whether a click lands, and
/// whether a control still says what state it is in when Windows high contrast drops its colors.
/// </summary>
[Trait("Category", TestCategories.Functional)]
[Trait("Category", "Accessibility")]
public class KeyboardAndDisplayModeTests : E2ETestBase
{
    private Task<bool> FocusIsOnAsync(string selector) =>
        Page.EvaluateAsync<bool>("selector => document.activeElement.matches(selector)", selector);

    [Fact]
    public async Task EscapeLeavesAPopoverAndReturnsToItsButton()
    {
        await NavigateAndWaitForBlazorAsync("/components/popover");
        var trigger = Page.Locator("main .popover-trigger").First;

        await trigger.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Page.Locator(".popover-content")).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(Page.Locator(".popover-content")).ToHaveCountAsync(0);
        await Assertions.Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task FocusOnAComboboxNamesNoOptionUntilAnArrowKeyMovesToOne()
    {
        await NavigateAndWaitForBlazorAsync("/components/combobox");
        var box = Page.GetByRole(AriaRole.Combobox, new() { Name = "Framework", Exact = true });

        await box.FocusAsync();
        await Assertions.Expect(box).ToHaveAttributeAsync("aria-expanded", "true");
        (await box.GetAttributeAsync("aria-activedescendant")).ShouldBeNull(
            "A screen reader would read the option and never the box.");

        await box.PressAsync("ArrowDown");
        await Assertions.Expect(box).ToHaveAttributeAsync("aria-activedescendant", "combobox-framework-option-0");
    }

    [Fact]
    public async Task ATreeItemIsNamedOnceAndItsExpandButtonIsNoTabStop()
    {
        await NavigateAndWaitForBlazorAsync("/components/treeview");
        var documents = Page.GetByRole(AriaRole.Treeitem, new() { Name = "Documents", Exact = true }).First;

        await documents.FocusAsync();
        await Page.Keyboard.PressAsync("Tab");

        (await FocusIsOnAsync(".tree-node-toggle")).ShouldBeFalse();
    }

    [Fact]
    public async Task TheSkipLinkMovesFocusToThePage()
    {
        await NavigateAndWaitForBlazorAsync("/components/button");
        var skip = Page.GetByRole(AriaRole.Link, new() { Name = "Skip to content", Exact = true });

        await skip.FocusAsync();
        await Assertions.Expect(skip).ToBeInViewportAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(Page.Locator("main")).ToBeFocusedAsync();
        Page.Url.ShouldEndWith("/components/button");
    }

    [Fact]
    public async Task EveryCodeBlockAndCopyButtonSaysWhichExampleItIs()
    {
        await NavigateAndWaitForBlazorAsync("/components/button");
        await Assertions.Expect(Page.Locator("main .code-block pre[aria-label='Sizes, RAZOR code']")).ToHaveCountAsync(1);

        var names = await Page.Locator("main .code-block button").EvaluateAllAsync<string[]>(
            "buttons => buttons.map(button => button.getAttribute('aria-label'))");
        names.ShouldContain("Copy Sizes, RAZOR code");
        names.ShouldBeUnique();
    }

    [Fact]
    public async Task TabLeavesATransferList()
    {
        await NavigateAndWaitForBlazorAsync("/components/transferlist");
        await Page.Locator("main [role=option]").First.FocusAsync();

        await Page.Keyboard.PressAsync("Tab");

        (await FocusIsOnAsync("[role=option]")).ShouldBeFalse("Tab must move on from the list.");
    }

    [Fact]
    public async Task ArrowKeysMoveThroughACalendarAcrossMonths()
    {
        await NavigateAndWaitForBlazorAsync("/components/calendar");
        var grid = Page.Locator("main .calendar-days").First;
        await grid.Locator("[tabindex='0']").FocusAsync();

        foreach (var key in new[] { "PageDown", "Home", "ArrowLeft", "PageUp", "ArrowDown", "End" })
        {
            await Page.Keyboard.PressAsync(key);
            await Assertions.Expect(grid.Locator("[tabindex='0']")).ToBeFocusedAsync();
        }
    }

    [Fact]
    public async Task AToastCanBeClosedWithThePointer()
    {
        await NavigateAndWaitForBlazorAsync("/components/toast");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Show Success Toast" }).First.ClickAsync();

        await Page.Locator(".vibe-toast .toast-close").ClickAsync(new() { Timeout = 4000 });

        await Assertions.Expect(Page.Locator(".vibe-toast")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task TheSortArrowOfAGridFollowsTheTextColorInDarkMode()
    {
        await NavigateAndWaitForBlazorAsync("/components/vibegrid");
        var grid = Page.GetByTestId("grid-list");
        await grid.Locator("button.col-title").First.ClickAsync();

        // QuickGrid's structural CSS paints a black image over whatever color the arrow is given.
        await Assertions
            .Expect(grid.Locator(".col-sort-asc .sort-indicator"))
            .ToHaveCSSAsync("background-image", "none");
    }

    [Fact]
    public async Task ReachingTheLastPageOfAGridKeepsFocusOnTheArrow()
    {
        await NavigateAndWaitForBlazorAsync("/components/vibegrid");
        var next = Page.GetByTestId("grid-list").GetByRole(AriaRole.Button, new() { Name = "Go to next page" });
        await next.FocusAsync();

        for (var page = 2; page <= 10; page++)
        {
            await Page.Keyboard.PressAsync("Enter");
            await Assertions
                .Expect(Page.GetByTestId("grid-list").Locator("[aria-current=page]"))
                .ToHaveTextAsync(page.ToString());
        }

        await Assertions.Expect(next).ToBeFocusedAsync();
        await Assertions.Expect(next).ToHaveAttributeAsync("aria-disabled", "true");
    }

    [Fact]
    public async Task ATooltipStaysOnAPhoneScreen()
    {
        await Page.SetViewportSizeAsync(320, 640);
        await NavigateAndWaitForBlazorAsync("/components/tooltip");

        await Page.Locator("main .vibe-tooltip .trigger").First.HoverAsync();
        var tooltip = Page.Locator(".tooltip-content.visible[data-floating]");
        await tooltip.WaitForAsync();

        var box = (await tooltip.BoundingBoxAsync()).ShouldNotBeNull();
        box.X.ShouldBeGreaterThanOrEqualTo(0);
        (box.X + box.Width).ShouldBeLessThanOrEqualTo(320);
    }

    [Theory]
    [InlineData("/components/switch", ".vibe-switch", "input:checked", "input:not(:checked)")]
    [InlineData("/components/tabs", ".vibe-tabs-trigger", "[aria-selected=true]", "[aria-selected=false]")]
    [InlineData("/components/togglegroup", ".vibe-toggle-group-item", "[aria-pressed=true]", "[aria-pressed=false]")]
    public async Task HighContrastStillShowsWhichOneIsOn(string route, string control, string on, string off)
    {
        await Page.EmulateMediaAsync(
            new() { ForcedColors = ForcedColors.Active, ReducedMotion = ReducedMotion.Reduce }
        );
        await NavigateAndWaitForBlazorAsync(route);

        // The switch draws its state beside the input that holds it; the others draw it themselves.
        const string background =
            "element => getComputedStyle(element.nextElementSibling?.matches('.switch-thumb') ? element.nextElementSibling : element).backgroundColor";
        var scope = control == ".vibe-switch" ? $"main {control} " : $"main {control}";
        var onColor = await Page.Locator(scope + on).First.EvaluateAsync<string>(background);
        var offColor = await Page.Locator(scope + off).First.EvaluateAsync<string>(background);

        onColor.ShouldNotBe(offColor);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/installation")]
    [InlineData("/components")]
    [InlineData("/components/button")]
    public async Task APageFitsA320PixelWindow(string route)
    {
        // The width a 1280 pixel window has left at 400% zoom.
        await Page.SetViewportSizeAsync(320, 640);
        await NavigateAndWaitForBlazorAsync(route);

        (await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth")).ShouldBeLessThanOrEqualTo(320);
    }
}

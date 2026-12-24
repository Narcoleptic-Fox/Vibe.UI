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

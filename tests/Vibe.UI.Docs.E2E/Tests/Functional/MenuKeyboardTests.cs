using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

[Trait("Category", TestCategories.Functional)]
[Trait("Category", "Accessibility")]
public class MenuKeyboardTests : E2ETestBase
{
    [Fact]
    public async Task DropdownMenuSupportsRovingFocusTypeaheadAndEscapeRestoration()
    {
        await NavigateAndWaitForBlazorAsync("/components/dropdown");

        var trigger = Page.Locator(".dropdown-trigger").First;
        await trigger.FocusAsync();
        await trigger.PressAsync("ArrowDown");

        var menu = Page.Locator(".dropdown-content[role='menu']").First;
        await menu.WaitForAsync();
        await ExpectActiveTextAsync("Profile");

        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectActiveTextAsync("Settings");
        await Page.Keyboard.PressAsync("End");
        await ExpectActiveTextAsync("Log out");
        await Page.Keyboard.PressAsync("Home");
        await ExpectActiveTextAsync("Profile");
        await Page.Keyboard.PressAsync("s");
        await ExpectActiveTextAsync("Settings");

        await Page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        await WaitForFocusedAsync(trigger);

        await trigger.PressAsync("ArrowUp");
        await menu.WaitForAsync();
        await ExpectActiveTextAsync("Log out");

        await Page.Keyboard.PressAsync("Tab");
        await menu.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        (await trigger.GetAttributeAsync("aria-expanded")).ShouldBe("false");
    }

    [Fact]
    public async Task ContextMenuSupportsKeyboardPositioningNavigationAndEscapeRestoration()
    {
        await NavigateAndWaitForBlazorAsync("/components/dropdown");

        var trigger = Page.Locator(".context-trigger").First;
        await trigger.FocusAsync();
        var triggerBounds = await trigger.BoundingBoxAsync();
        triggerBounds.ShouldNotBeNull();

        await trigger.PressAsync("Shift+F10");

        var menu = Page.Locator(".context-content[role='menu']").First;
        await menu.WaitForAsync();
        await ExpectActiveTextAsync("Open");

        var menuBounds = await menu.BoundingBoxAsync();
        menuBounds.ShouldNotBeNull();
        menuBounds.Y.ShouldBeGreaterThanOrEqualTo(triggerBounds.Y);

        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectActiveTextAsync("Rename");
        await Page.Keyboard.PressAsync("d");
        await ExpectActiveTextAsync("Download");

        await Page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        await WaitForFocusedAsync(trigger);

        await trigger.PressAsync("Shift+F10");
        await menu.WaitForAsync();
        await ExpectActiveTextAsync("Open");
        await Page.Keyboard.PressAsync("Enter");
        await menu.WaitForAsync(new() { State = WaitForSelectorState.Detached });
        await WaitForFocusedAsync(trigger);
    }

    [Fact]
    public async Task AMenuInAScrollingAreaIsNotCutOffAndFollowsItsButton()
    {
        await NavigateAndWaitForBlazorAsync("/components/dropdown");
        await WaitForCodeSamplesAsync();
        var area = Page.GetByTestId("dropdown-scroll-area");
        var trigger = area.GetByRole(AriaRole.Button, new() { Name = "Actions for A-1042" });
        await area.EvaluateAsync("e => e.scrollIntoView({ block: 'center', behavior: 'instant' })");
        // Clicked from here: Playwright's click can scroll the button to the window's edge first,
        // where the menu opens upwards.
        await trigger.EvaluateAsync("e => e.click()");

        var menu = area.Locator(".dropdown-content");
        var last = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Cancel" });
        var areaBox = (await area.BoundingBoxAsync()).ShouldNotBeNull();
        var itemBox = (await last.BoundingBoxAsync()).ShouldNotBeNull();
        (itemBox.Y + itemBox.Height).ShouldBeGreaterThan(areaBox.Y + areaBox.Height, "the menu hangs out of the area");
        await area.EvaluateAsync("e => e.scrollTop = 30");
        await Page.WaitForFunctionAsync(
            """
            () => {
                const area = document.querySelector('[data-testid=dropdown-scroll-area]');
                const menu = area.querySelector('.dropdown-content');
                const button = menu.parentElement.querySelector('.dropdown-trigger').getBoundingClientRect();
                return area.scrollTop === 30 && Math.abs(parseFloat(menu.style.top) - button.bottom - 8) < 1;
            }
            """);

        // Clicked at a point, as a person does: something over it would take the click.
        itemBox = (await last.BoundingBoxAsync()).ShouldNotBeNull();
        await Page.Mouse.ClickAsync(itemBox.X + (itemBox.Width / 2), itemBox.Y + (itemBox.Height / 2));
        await Assertions.Expect(Page.GetByTestId("dropdown-last-action")).ToHaveTextAsync("Last action: Cancelled A-1042");
    }

    [Fact]
    public async Task AMenuOpensUpwardsWithoutRoomBelowAndStaysInsideANarrowWindow()
    {
        await Page.SetViewportSizeAsync(390, 600);
        await NavigateAndWaitForBlazorAsync("/components/dropdown");
        await WaitForCodeSamplesAsync();
        var trigger = Page.GetByRole(AriaRole.Button, new() { Name = "Actions for A-1042" });
        await trigger.EvaluateAsync(
            """
            e => {
                // Clicked from here: Playwright's click can scroll the button to the middle first,
                // where the menu has room below.
                e.scrollIntoView({ block: 'end', behavior: 'instant' });
                e.click();
            }
            """);

        var menu = Page.Locator(".dropdown-content").First;
        await ExpectActiveTextAsync("Open");
        await menu.EvaluateAsync("e => Promise.all(e.getAnimations().map(animation => animation.finished))");
        var button = (await trigger.BoundingBoxAsync()).ShouldNotBeNull();
        var box = (await menu.BoundingBoxAsync()).ShouldNotBeNull();
        (box.Y + box.Height).ShouldBeLessThanOrEqualTo(button.Y);
        box.X.ShouldBeGreaterThanOrEqualTo(8);
        (box.X + box.Width).ShouldBeLessThanOrEqualTo(382);

        // A window too short for the menu: it scrolls, and the arrow keys bring items into view.
        await Page.SetViewportSizeAsync(390, 160);
        await trigger.EvaluateAsync("e => e.scrollIntoView({ block: 'center', behavior: 'instant' })");
        await Page.Keyboard.PressAsync("End");
        await ExpectActiveTextAsync("Cancel");
        await Page.WaitForFunctionAsync(
            """
            () => {
                const menu = document.querySelector('.dropdown-content').getBoundingClientRect();
                const item = document.activeElement.getBoundingClientRect();
                return menu.top >= 0 && menu.bottom <= innerHeight && item.top >= menu.top && item.bottom <= menu.bottom + 1;
            }
            """);
    }

    // The code samples are colored late, and the page moves when they are.
    private Task WaitForCodeSamplesAsync() =>
        Page.WaitForFunctionAsync(
            "() => [...document.querySelectorAll('.code-content')].every(content => content.querySelector('pre.shiki'))");

    private async Task ExpectActiveTextAsync(string expectedText)
    {
        await Page.WaitForFunctionAsync(
            "text => document.activeElement?.textContent?.trim().includes(text) === true",
            expectedText);
    }

    private async Task WaitForFocusedAsync(ILocator locator)
    {
        var elementId = await locator.GetAttributeAsync("id");
        elementId.ShouldNotBeNullOrWhiteSpace();
        await Page.WaitForFunctionAsync(
            "id => document.activeElement?.id === id",
            elementId);
    }
}

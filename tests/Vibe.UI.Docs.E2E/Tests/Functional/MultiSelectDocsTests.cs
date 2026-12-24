using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// The MultiSelect page's live examples, driven in a browser: the things a component test cannot
/// see, which are where focus lands, whether a list is open, and what the size rules measure.
/// One page load walks all of it, because every test here costs a few seconds of a long suite.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public class MultiSelectDocsTests : E2ETestBase
{
    [Fact]
    public async Task SizesSearchClearingAndFocusBehaveInABrowser()
    {
        await NavigateAndWaitForBlazorAsync("/components/multiselect");

        // Sizes: the box height of each, with a tag in it.
        (await BoxHeightAsync("multiselect-size-small")).ShouldBe(32, 0.5, "Small box height");
        (await BoxHeightAsync("multiselect-size-medium")).ShouldBe(40, 0.5, "Medium box height");
        (await BoxHeightAsync("multiselect-size-large")).ShouldBe(48, 0.5, "Large box height");

        // Tag remove and clear buttons are 24px targets without making the small box taller.
        var smallRemove = await Select("multiselect-size-small")
            .GetByRole(AriaRole.Button, new() { Name = "Remove Bug", Exact = true })
            .BoundingBoxAsync();
        smallRemove.ShouldNotBeNull();
        smallRemove.Width.ShouldBeGreaterThanOrEqualTo(23.5f, "Remove button width");
        smallRemove.Height.ShouldBeGreaterThanOrEqualTo(23.5f, "Remove button height");
        var clear = await Select("multiselect-tags")
            .GetByRole(AriaRole.Button, new() { Name = "Clear selection", Exact = true })
            .BoundingBoxAsync();
        clear.ShouldNotBeNull();
        clear.Width.ShouldBeGreaterThanOrEqualTo(23.5f, "Clear button width");
        clear.Height.ShouldBeGreaterThanOrEqualTo(23.5f, "Clear button height");

        // Ids with a label function: the list is searched by the name shown, and reports the id.
        var owners = Select("multiselect-owners");
        var ownersInput = Page.Locator("#multiselect-owners");
        await ownersInput.FocusAsync();
        await ownersInput.PressAsync("Escape");
        await Assertions.Expect(owners.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(0);

        // Typing into the closed list opens it.
        await ownersInput.PressSequentiallyAsync("ken");
        await Assertions.Expect(owners.GetByRole(AriaRole.Option)).ToHaveCountAsync(1);
        await owners
            .GetByRole(AriaRole.Option, new() { Name = "Kenji Mori", Exact = true })
            .ClickAsync();
        await Assertions
            .Expect(Page.Locator("#multiselect-owners-value"))
            .ToHaveTextAsync("Value: 102");

        // Tab leaves the text box, and the list closes behind it.
        await ownersInput.FocusAsync();
        await Assertions.Expect(owners.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(1);
        await ownersInput.PressAsync("Tab");
        await Assertions.Expect(owners.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(0);

        // Clear selection: one click empties it, focus lands on the text box, the list stays shut.
        var tags = Select("multiselect-tags");
        await tags.GetByRole(AriaRole.Button, new() { Name = "Clear selection", Exact = true })
            .ClickAsync();
        await Assertions
            .Expect(Page.Locator("#multiselect-tags-value"))
            .ToHaveTextAsync("Value: none");
        await Assertions.Expect(Page.Locator("#multiselect-tags")).ToBeFocusedAsync();
        await Assertions.Expect(tags.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(0);
        await Assertions.Expect(tags.Locator(".multiselect-tag")).ToHaveCountAsync(0);

        // Removing a tag sends focus to the text box too, not to the page body.
        var frameworks = Select("multiselect-frameworks");
        await frameworks
            .GetByRole(AriaRole.Button, new() { Name = "Remove Blazor", Exact = true })
            .ClickAsync();
        await Assertions
            .Expect(Page.Locator("#multiselect-frameworks-value"))
            .ToHaveTextAsync("Value: none");
        await Assertions.Expect(Page.Locator("#multiselect-frameworks")).ToBeFocusedAsync();
        await Assertions.Expect(frameworks.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(0);

        // Clear search does the same, and leaves the selection alone.
        var mediumInput = Page.Locator("#multiselect-size-medium");
        var medium = Select("multiselect-size-medium");
        await mediumInput.FillAsync("feat");
        await medium
            .GetByRole(AriaRole.Button, new() { Name = "Clear search", Exact = true })
            .ClickAsync();
        await Assertions.Expect(mediumInput).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(mediumInput).ToBeFocusedAsync();
        await Assertions.Expect(medium.Locator(".multiselect-tag")).ToHaveCountAsync(1);

        // Focus leaving the control closes its list. With Medium's list open from the search
        // above, one click on Large's text box opens Large and leaves one list on the page.
        var allLists = Page.GetByRole(AriaRole.Listbox);
        await Assertions.Expect(medium.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(1);
        var large = Select("multiselect-size-large");
        await Page.Locator("#multiselect-size-large").ClickAsync();
        await Assertions.Expect(large.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(1);
        await Assertions.Expect(allLists).ToHaveCountAsync(1);
        await Assertions.Expect(Page.Locator("#multiselect-size-large")).ToBeFocusedAsync();

        // The same when the click lands on the box and not the text box: here the chevron.
        var small = Select("multiselect-size-small");
        await small.Locator(".multiselect-chevron").ClickAsync();
        await Assertions.Expect(small.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(1);
        await Assertions.Expect(allLists).ToHaveCountAsync(1);
        await Assertions.Expect(Page.Locator("#multiselect-size-small")).ToBeFocusedAsync();

        // Clicks inside the control land without the list closing first. The list is marked, so
        // one that closed and reopened would be a new element without the mark.
        var smallList = small.GetByRole(AriaRole.Listbox);
        await smallList.EvaluateAsync("list => list.setAttribute('data-kept', 'yes')");
        await small.GetByRole(AriaRole.Option, new() { Name = "Docs", Exact = true }).ClickAsync();
        await Assertions.Expect(small.Locator(".multiselect-tag")).ToHaveCountAsync(2);
        await small
            .GetByRole(AriaRole.Button, new() { Name = "Remove Bug", Exact = true })
            .ClickAsync();
        await Assertions.Expect(small.Locator(".multiselect-tag")).ToHaveCountAsync(1);
        await Assertions.Expect(smallList).ToHaveAttributeAsync("data-kept", "yes");
        await Assertions.Expect(Page.Locator("#multiselect-size-small")).ToBeFocusedAsync();

        // The chevron closes the open list, and a click on the page outside closes one too.
        await small.Locator(".multiselect-chevron").ClickAsync();
        await Assertions.Expect(allLists).ToHaveCountAsync(0);
        await Page.Locator("#multiselect-size-small").ClickAsync();
        await Assertions.Expect(allLists).ToHaveCountAsync(1);
        await Page.Locator("h1").ClickAsync();
        await Assertions.Expect(allLists).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task ALongListDrawsOnlyWhatIsNearViewAndKeepsTheKeyboardWorking()
    {
        await NavigateAndWaitForBlazorAsync("/components/multiselect");

        var parts = Select("multiselect-parts");
        var input = Page.Locator("#multiselect-parts");
        var options = parts.GetByRole(AriaRole.Option);
        await input.FocusAsync();
        await Assertions.Expect(options.First).ToHaveTextAsync("Part 001");
        await Assertions.Expect(options.First).ToHaveAttributeAsync("aria-setsize", "500");
        (await options.CountAsync()).ShouldBeLessThan(60, "Options drawn for a list of 500");

        // Up from the top goes to the far end, which has not been drawn yet.
        await input.PressAsync("ArrowUp");
        await ExpectHighlightedInViewAsync("Part 500");
        (await options.CountAsync()).ShouldBeLessThan(60, "Options drawn at the end of the list");

        // And Down wraps back to the start.
        await input.PressAsync("ArrowDown");
        await ExpectHighlightedInViewAsync("Part 001");

        // Holding Down, faster than the list is redrawn. A pointer resting on the list must not
        // take the highlight when options scroll under it.
        var list = await parts.GetByRole(AriaRole.Listbox).BoundingBoxAsync();
        list.ShouldNotBeNull();
        await Page.Mouse.MoveAsync(list.X + 40, list.Y + 14);
        await Page.Mouse.MoveAsync(list.X + 42, list.Y + 16);
        await ExpectHighlightedInViewAsync("Part 001");
        for (var i = 0; i < 40; i++)
        {
            await input.PressAsync("ArrowDown");
        }

        await ExpectHighlightedInViewAsync("Part 041");
        await input.PressAsync("Enter");
        await Assertions
            .Expect(Page.Locator("#multiselect-parts-value"))
            .ToHaveTextAsync("Value: 41");

        // Search covers options that were never drawn, and starts from the top of the matches.
        await input.PressSequentiallyAsync("49");
        await Assertions.Expect(options.First).ToHaveTextAsync("Part 049");
        await input.PressAsync("ArrowDown");
        await ExpectHighlightedInViewAsync("Part 049");
        await input.FillAsync("499");
        await Assertions.Expect(options).ToHaveCountAsync(1);
        await options.First.ClickAsync();
        await Assertions
            .Expect(Page.Locator("#multiselect-parts-value"))
            .ToHaveTextAsync("Value: 41, 499");

        // aria-activedescendant has to name an option that is on the page, and in view.
        async Task ExpectHighlightedInViewAsync(string text) =>
            await Page.WaitForFunctionAsync(
                """
                ([inputId, text]) => {
                  const id = document.getElementById(inputId).getAttribute('aria-activedescendant');
                  const option = id && document.getElementById(id);
                  if (!option || option.textContent.trim() !== text) return false;
                  const row = option.getBoundingClientRect();
                  const list = option.closest('[role=listbox]').getBoundingClientRect();
                  return row.top >= list.top - 1 && row.bottom <= list.bottom + 1;
                }
                """,
                new[] { "multiselect-parts", text }
            );
    }

    [Fact]
    public async Task EnterActsOnTheListAndDoesNotSubmitTheFormAroundIt()
    {
        await NavigateAndWaitForBlazorAsync("/components/multiselect");

        // The page has no form, so one is put around the live example, with the submit button that
        // makes a browser submit on Enter.
        await Page.EvaluateAsync(
            """
            () => {
              const select = document.getElementById('multiselect-owners').closest('.vibe-multiselect');
              const form = document.createElement('form');
              form.innerHTML = '<input id="plain-text" aria-label="Plain" /><button>Save</button>';
              form.dataset.submits = '0';
              form.id = 'enter-form';
              form.addEventListener('submit', event => {
                event.preventDefault();
                form.dataset.submits = String(Number(form.dataset.submits) + 1);
              });
              select.before(form);
              form.append(select);
            }
            """
        );
        var form = Page.Locator("#enter-form");

        // The form does submit on Enter from an ordinary text box.
        await Page.Locator("#plain-text").PressAsync("Enter");
        await Assertions.Expect(form).ToHaveAttributeAsync("data-submits", "1");

        var input = Page.Locator("#multiselect-owners");
        await input.FocusAsync();
        await input.PressAsync("ArrowDown");
        await input.PressAsync("Enter");
        await Assertions
            .Expect(Page.Locator("#multiselect-owners-value"))
            .ToHaveTextAsync("Value: 101");

        // Enter also opens a closed list.
        await input.PressAsync("Escape");
        await Assertions.Expect(Page.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(0);
        await input.PressAsync("Enter");
        await Assertions.Expect(Page.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(1);

        await Assertions.Expect(form).ToHaveAttributeAsync("data-submits", "1");
    }

    private ILocator Select(string inputId) =>
        Page.Locator(".vibe-multiselect").Filter(new() { Has = Page.Locator($"#{inputId}") });

    private async Task<double> BoxHeightAsync(string inputId)
    {
        var box = await Select(inputId).Locator(".multiselect-container").BoundingBoxAsync();
        box.ShouldNotBeNull();
        return box.Height;
    }
}

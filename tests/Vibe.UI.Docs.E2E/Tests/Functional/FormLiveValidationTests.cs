using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// The Form page's preview in a real browser: typed inputs tell the form when a field changes, so
/// a message clears when the field is put right, and a number being typed is not judged halfway.
/// Keys are pressed one at a time; a burst hides what happens between them.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public class FormLiveValidationTests : E2ETestBase
{
    private ILocator Name => Page.Locator("#name");

    private ILocator TeamSize => Page.Locator("#team-size");

    private ILocator Error(string fieldId) => Page.Locator($"#{fieldId}-error");

    [Fact]
    public async Task AMessageAppearsAndClearsAsTheFieldIsLeft()
    {
        // No submit until the end: every message before it comes from the form being told a
        // field changed.
        await NavigateAndWaitForBlazorAsync("/components/form");

        await Name.ClickAsync();
        await Name.PressSequentiallyAsync("Ada", new() { Delay = 60 });
        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Error("name")).ToHaveCountAsync(0);

        await Name.FillAsync(string.Empty);
        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Error("name")).ToHaveTextAsync("Name is required");

        await Name.ClickAsync();
        await Name.PressSequentiallyAsync("Grace", new() { Delay = 60 });
        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Error("name")).ToHaveCountAsync(0);

        // A field that was never touched has not been judged.
        await Assertions.Expect(Error("team-size")).ToHaveCountAsync(0);

        // Enter submits the form, and a submit judges every field. The fields carry the required
        // attribute; the form is written novalidate, so it is the form's own message that
        // shows and not the browser's bubble, which would have stopped the submit unseen.
        await Name.ClickAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Error("team-size")).ToBeVisibleAsync();
        await Assertions.Expect(Error("name")).ToHaveCountAsync(0);
        (await Page.Locator("form").First.EvaluateAsync<bool>("form => form.noValidate")).ShouldBeTrue();
    }

    [Fact]
    public async Task ANumberIsJudgedWhenItIsLeftNotWhileItIsTyped()
    {
        await NavigateAndWaitForBlazorAsync("/components/form");

        await TeamSize.ClickAsync();
        await Page.Keyboard.PressAsync("7");
        await Page.Keyboard.PressAsync("0");
        await Page.Keyboard.PressAsync("0");
        await Page.WaitForTimeoutAsync(300);

        // 700 is out of range, but it may be on its way to something else: nothing yet.
        await Assertions.Expect(Error("team-size")).ToHaveCountAsync(0);

        await Page.Keyboard.PressAsync("Tab");
        await Assertions
            .Expect(Error("team-size"))
            .ToHaveTextAsync("Team size must be between 1 and 500");

        await TeamSize.ClickAsync();
        await Page.Keyboard.PressAsync("Backspace");
        await Page.WaitForTimeoutAsync(300);

        // 70 is fine, but the message stays until the field is left: it is judged once, there.
        await Assertions
            .Expect(Error("team-size"))
            .ToHaveTextAsync("Team size must be between 1 and 500");

        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Error("team-size")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task AHalfTypedNegativeNumberKeepsItsMinusSignAndRaisesNoMessage()
    {
        await NavigateAndWaitForBlazorAsync("/components/form");

        await TeamSize.ClickAsync();
        await Page.Keyboard.PressAsync("-");
        await Page.WaitForTimeoutAsync(300);

        await Assertions.Expect(Error("team-size")).ToHaveCountAsync(0);

        await Page.Keyboard.PressAsync("5");
        await Assertions.Expect(TeamSize).ToHaveValueAsync("-5");
        await Page.Keyboard.PressAsync("Tab");

        await Assertions
            .Expect(Error("team-size"))
            .ToHaveTextAsync("Team size must be between 1 and 500");
    }

    // Pressing the button takes focus from the field, which judges it. The message comes or goes
    // while the button is held down, and the button used to move from under the pointer.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task APressOnTheButtonStillClicksItWhenLeavingAFieldMovesTheForm(bool messageGoes)
    {
        await NavigateAndWaitForBlazorAsync("/components/form");
        var submit = Page.GetByRole(AriaRole.Button, new() { Name = "Create account" });
        var status = Page.GetByText(messageGoes ? "Account details are valid." : "Review the highlighted fields.");

        await Name.FillAsync("Ada");
        await Page.Locator("#email").FillAsync("ada@example.com");
        await TeamSize.FillAsync(messageGoes ? "700" : "7");
        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Error("team-size")).ToHaveCountAsync(messageGoes ? 1 : 0);

        await TeamSize.FillAsync(messageGoes ? "7" : "700");
        await submit.ScrollIntoViewIfNeededAsync();
        var before = (await submit.BoundingBoxAsync()).ShouldNotBeNull();

        // Near the edge that a move of one line uncovers.
        await Page.Mouse.MoveAsync(before.X + 20, messageGoes ? before.Y + before.Height - 4 : before.Y + 4);
        await Page.Mouse.DownAsync();
        await Assertions.Expect(Error("team-size")).ToHaveCountAsync(messageGoes ? 0 : 1);
        var during = (await submit.BoundingBoxAsync()).ShouldNotBeNull();
        during.Y.ShouldBe(before.Y, 0.5, "the button stays under the pointer while it is held");
        await Page.Mouse.UpAsync();

        await Assertions.Expect(status).ToBeVisibleAsync();

        // Once the press is over the form takes the size its messages need.
        await Page.WaitForFunctionAsync(
            "() => [...document.querySelectorAll('.form-field-container')].every(field => field.style.height === '')");
        var after = (await submit.BoundingBoxAsync()).ShouldNotBeNull();
        Math.Abs(after.Y - before.Y).ShouldBeGreaterThan(10);
    }
}

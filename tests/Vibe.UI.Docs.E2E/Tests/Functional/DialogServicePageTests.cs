using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// B4.2 in a browser: the dialog service's dialogs on the Dialog page. Each ends with an answer
/// of its own type or is dismissed, and the page prints which.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public class DialogServicePageTests : E2ETestBase
{
    private ILocator Result => Page.GetByTestId("dialog-service-result");

    private ILocator Dialog => Page.GetByRole(AriaRole.Dialog);

    private async Task OpenAsync()
    {
        await NavigateAndWaitForBlazorAsync("/components/dialog");
        await Assertions.Expect(Result).ToHaveTextAsync("Nothing asked yet.");
    }

    private async Task AskAsync(string which)
    {
        await Page.GetByTestId($"dialog-service-{which}").ClickAsync();
        await Assertions.Expect(Dialog).ToBeVisibleAsync();
        await Assertions.Expect(Dialog).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task ATypedDialogGivesBackItsAnswerAndZeroIsAnAnswer()
    {
        await OpenAsync();

        await AskAsync("typed");
        await Page.GetByTestId("dialog-service-three").ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Typed: 3");
        await Assertions.Expect(Dialog).ToHaveCountAsync(0);

        // Zero is an answer and is printed as one, not as a dismissal.
        await AskAsync("typed");
        await Page.GetByTestId("dialog-service-none").ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Typed: 0");
    }

    [Fact]
    public async Task EscapeAClickOutsideTheCloseButtonAndTheDialogsOwnCancelAllDismiss()
    {
        await OpenAsync();

        await AskAsync("typed");
        await Page.GetByTestId("dialog-service-three").ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Typed: 3");

        await AskAsync("typed");
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(Result).ToHaveTextAsync("Typed: dismissed");
        await Assertions.Expect(Dialog).ToHaveCountAsync(0);

        await AskAsync("typed");
        await Page.GetByTestId("dialog-service-three").ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Typed: 3");
        await AskAsync("typed");
        await Page.GetByTestId("dialog-service-cancel").ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Typed: dismissed");

        await AskAsync("typed");
        await Page.GetByTestId("dialog-service-three").ClickAsync();
        await AskAsync("typed");
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Typed: dismissed");

        // Outside the dialog: the top left corner of the page, which the overlay covers.
        await AskAsync("typed");
        await Page.GetByTestId("dialog-service-three").ClickAsync();
        await AskAsync("typed");
        await Page.Mouse.ClickAsync(5, 5);
        await Assertions.Expect(Result).ToHaveTextAsync("Typed: dismissed");
        await Assertions.Expect(Dialog).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task ConfirmIsTrueOnlyForItsOkButton()
    {
        await OpenAsync();

        await AskAsync("confirm");
        await Assertions.Expect(Dialog).ToContainTextAsync("It cannot be undone.");
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Remove" }).ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Confirm: true");

        await AskAsync("confirm");
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Keep" }).ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Confirm: false");

        await AskAsync("confirm");
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Remove" }).ClickAsync();
        await AskAsync("confirm");
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(Result).ToHaveTextAsync("Confirm: false");
    }

    [Fact]
    public async Task APromptOpensWithItsBoxFocusedAndGivesTheTextOrNothing()
    {
        await OpenAsync();

        await AskAsync("prompt");
        var box = Dialog.GetByRole(AriaRole.Textbox, new() { Name = "What should it be called?" });
        await Assertions.Expect(box).ToBeFocusedAsync();
        await Assertions.Expect(box).ToHaveValueAsync("Part 7");

        // Typed where the focus already is, with no click.
        await Page.Keyboard.PressAsync("ControlOrMeta+a");
        await Page.Keyboard.TypeAsync("Gasket");
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Prompt: \"Gasket\"");

        await AskAsync("prompt");
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
        await Assertions.Expect(Result).ToHaveTextAsync("Prompt: cancelled");
    }

    [Fact]
    public async Task ARequiredReasonHoldsTheButtonUntilSomethingIsTyped()
    {
        await OpenAsync();
        await AskAsync("reason");
        var box = Dialog.GetByRole(AriaRole.Textbox, new() { Name = "Why is it cancelled?" });
        var ok = Dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel order" });
        await Assertions.Expect(box).ToBeFocusedAsync();
        await Assertions.Expect(ok).ToBeDisabledAsync();

        await Page.Keyboard.TypeAsync("  ");
        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(ok).ToBeDisabledAsync();
        await Assertions.Expect(Dialog).ToBeVisibleAsync();

        await Page.Keyboard.TypeAsync("Out of stock");
        await Assertions.Expect(ok).ToBeEnabledAsync();
        (await ok.EvaluateAsync<bool>(
            """
            e => {
                const probe = document.createElement('i');
                probe.style.backgroundColor = 'var(--vibe-destructive)';
                document.body.append(probe);
                const wanted = getComputedStyle(probe).backgroundColor;
                probe.remove();
                return getComputedStyle(e).backgroundColor === wanted;
            }
            """)).ShouldBeTrue("the button takes the destructive color");

        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Result).ToHaveTextAsync("Reason: \"Out of stock\"");
        await Assertions.Expect(Dialog).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task TheBuiltInDialogsAreDrawnLikeTheLibrarysButtonsAndInputs()
    {
        // They had no styles at all: nothing on the site had ever shown one.
        await OpenAsync();
        await AskAsync("prompt");

        async Task<double> HeightOf(ILocator locator) =>
            (await locator.BoundingBoxAsync()).ShouldNotBeNull().Height;

        (await HeightOf(Dialog.Locator(".vibe-dialog-input"))).ShouldBe(40, 0.5);
        (await HeightOf(Dialog.Locator(".vibe-dialog-button-primary"))).ShouldBe(40, 0.5);
        (await HeightOf(Dialog.Locator(".vibe-dialog-button-secondary"))).ShouldBe(40, 0.5);

        string[] primary = await Dialog.Locator(".vibe-dialog-button-primary").EvaluateAsync<string[]>(
            "e => [getComputedStyle(e).backgroundColor, getComputedStyle(document.documentElement).getPropertyValue('--vibe-primary')]");
        primary[0].ShouldNotBe("rgba(0, 0, 0, 0)");
        primary[0].ShouldNotBe("rgb(239, 239, 239)", "that is a browser's own button");
    }

    [Theory]
    [InlineData("confirm", 1280, 720)]
    [InlineData("prompt", 1280, 720)]
    [InlineData("warning", 1280, 720)]
    [InlineData("reason", 1280, 720)]
    [InlineData("confirm", 390, 844)]
    [InlineData("prompt", 390, 844)]
    [InlineData("warning", 390, 844)]
    [InlineData("reason", 390, 844)]
    public async Task AnOpenBuiltInDialogFitsPassesAxeAndHasTargetsAFingerCanHit(string which, int width, int height)
    {
        // No other test looks at a page with one of these open.
        await Page.SetViewportSizeAsync(width, height);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        var failures = new List<string>();

        foreach (var theme in new[] { "light", "dark" })
        {
            await OpenAsync();
            await Page.EvaluateAsync("theme => document.documentElement.classList.toggle('dark', theme === 'dark')", theme);
            await AskAsync(which);

            var box = (await Dialog.BoundingBoxAsync()).ShouldNotBeNull();
            if (box.X < 0 || box.X + box.Width > width + 0.5)
            {
                failures.Add($"{which} ({theme}, {width}px): the dialog runs off the side of the page.");
            }

            foreach (var control in await Dialog.Locator("button, input").AllAsync())
            {
                var size = (await control.BoundingBoxAsync()).ShouldNotBeNull();
                if (size.Width < 23.5 || size.Height < 23.5)
                {
                    failures.Add($"{which} ({theme}, {width}px): a control is {size.Width:F1}x{size.Height:F1}px.");
                }
            }

            var result = await Page.RunAxe();
            failures.AddRange(result.Violations
                .Where(violation => violation.Impact is "critical" or "serious")
                .Select(violation => $"{which} ({theme}, {width}px): {violation.Id}: {violation.Help} "
                    + string.Join(" | ", violation.Nodes.Select(node => node.Html).Take(2))));
        }

        failures.ShouldBeEmpty(string.Join(Environment.NewLine, failures));
    }

    [Theory]
    [InlineData(".date-icon", ".date-popup", 720)]
    [InlineData(".daterange-icon", ".daterange-popup", 720)]
    [InlineData(".multiselect-input", ".multiselect-dropdown", 720)]
    [InlineData(".popover-trigger", ".popover-content", 720)]
    [InlineData(".combobox-input", ".combobox-content", 720)]
    [InlineData(".vibe-color-picker-preview", ".vibe-color-picker-popover", 720)]
    [InlineData(".mentions-input", ".mentions-suggestions", 720)]
    // A window with too little room on either side: the panel gets shorter and scrolls.
    [InlineData(".date-icon", ".date-popup", 420)]
    [InlineData(".combobox-input", ".combobox-content", 420)]
    public async Task APanelOpenedInADialogIsNotCutOffByIt(string opener, string panelSelector, int windowHeight)
    {
        await Page.SetViewportSizeAsync(1280, windowHeight);
        await OpenAsync();
        await Page.GetByTestId("dialog-fields-open").ClickAsync();
        var fields = Page.GetByTestId("dialog-fields");
        await OpenPanelAsync(fields, opener);
        var panel = fields.Locator(panelSelector);
        await panel.WaitForAsync();
        await panel.EvaluateAsync("e => Promise.all(e.getAnimations().map(animation => animation.finished))");

        // Asked of the browser at each corner: something that cut the panel off, or lay over it,
        // would be what is found there.
        var hidden = await panel.EvaluateAsync<string>(
            """
            panel => {
                const { left, top, right, bottom } = panel.getBoundingClientRect();
                const inset = 10;
                return [[left + inset, top + inset], [right - inset, top + inset], [left + inset, bottom - inset], [right - inset, bottom - inset]]
                    .filter(([x, y]) => !panel.contains(document.elementFromPoint(x, y)))
                    .map(point => point.map(Math.round).join(","))
                    .join(" ");
            }
            """);
        hidden.ShouldBeEmpty();
        if (panelSelector is ".combobox-content" or ".multiselect-dropdown")
        {
            var width = (await panel.BoundingBoxAsync()).ShouldNotBeNull().Width;
            var anchor = panelSelector == ".combobox-content" ? ".combobox-trigger" : ".multiselect-container";
            width.ShouldBe((await fields.Locator(anchor).BoundingBoxAsync()).ShouldNotBeNull().Width, 1);
        }
    }

    [Theory]
    [InlineData(".date-icon", ".date-popup")]
    [InlineData(".daterange-icon", ".daterange-popup")]
    [InlineData(".multiselect-input", ".multiselect-dropdown")]
    [InlineData(".popover-trigger", ".popover-content")]
    [InlineData(".combobox-input", ".combobox-content")]
    [InlineData(".vibe-color-picker-preview", ".vibe-color-picker-popover")]
    [InlineData(".mentions-input", ".mentions-suggestions")]
    public async Task EscapeClosesAPanelInADialogBeforeTheDialog(string opener, string panelSelector)
    {
        await OpenAsync();
        await Page.GetByTestId("dialog-fields-open").ClickAsync();
        var fields = Page.GetByTestId("dialog-fields");
        await OpenPanelAsync(fields, opener);
        await fields.Locator($"{panelSelector}[data-floating]").WaitForAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(fields.Locator(panelSelector)).ToHaveCountAsync(0);
        // Focus is back in the field, and not on the button that opened the dialog.
        await Page.WaitForFunctionAsync(
            "() => document.querySelector('[data-testid=dialog-fields]')?.contains(document.activeElement)");

        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(fields).ToHaveCountAsync(0);
    }

    private static async Task OpenPanelAsync(ILocator fields, string opener)
    {
        await fields.Locator(opener).ClickAsync();
        if (opener == ".mentions-input")
        {
            await fields.Locator(opener).PressSequentiallyAsync("@");
        }
    }

    [Fact]
    public async Task PanelsOpenedInADialogStillTakeAnAnswerAndLeaveTheDialogOpen()
    {
        await Page.SetViewportSizeAsync(1280, 420);
        await OpenAsync();
        await Page.GetByTestId("dialog-fields-open").ClickAsync();
        var fields = Page.GetByTestId("dialog-fields");

        var owner = fields.Locator(".combobox-input");
        await owner.ClickAsync();
        await fields.GetByRole(AriaRole.Option, new() { Name = "Femi" }).ClickAsync();
        await Assertions.Expect(owner).ToHaveValueAsync("Femi");

        await fields.Locator(".multiselect-input").ClickAsync();
        await fields.GetByRole(AriaRole.Option, new() { Name = "Urgent" }).ClickAsync();
        await Assertions.Expect(fields.Locator(".multiselect-tag")).ToHaveTextAsync("Urgent");
        await Page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(fields.Locator(".multiselect-dropdown")).ToHaveCountAsync(0);

        await fields.Locator(".popover-trigger").ClickAsync();
        await Page.WaitForFunctionAsync("() => document.activeElement?.classList.contains('popover-content')");
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(fields.Locator(".popover-content")).ToHaveCountAsync(0);

        // The arrow keys bring a day into view when the calendar has to scroll.
        await fields.Locator(".date-icon").ClickAsync();
        await Page.WaitForFunctionAsync("() => document.activeElement?.getAttribute('role') === 'gridcell'");
        for (var week = 0; week < 6; week++)
        {
            var before = await Page.EvaluateAsync<string>("() => document.activeElement.id");
            await Page.Keyboard.PressAsync("ArrowDown");
            await Page.WaitForFunctionAsync(
                """
                before => {
                    const day = document.activeElement;
                    if (day?.getAttribute('role') !== 'gridcell' || day.id === before) return false;
                    const panel = day.closest('.date-popup').getBoundingClientRect();
                    const box = day.getBoundingClientRect();
                    return box.top >= panel.top - 1 && box.bottom <= panel.bottom + 1;
                }
                """,
                before);
        }

        await Page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(fields.Locator(".date-popup")).ToHaveCountAsync(0);
        await Assertions.Expect(fields.Locator(".vibe-datepicker input")).Not.ToHaveValueAsync("");
        await Assertions.Expect(fields).ToBeVisibleAsync();
    }
}

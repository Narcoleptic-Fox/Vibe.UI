using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Functional;

/// <summary>
/// Holds the one height scale for controls that can share a row: 32, 40 and 48 pixels.
/// </summary>
[Trait("Category", TestCategories.Functional)]
public class ControlHeightScaleTests : E2ETestBase
{
    private static readonly (string Size, double Height)[] Scale =
    [
        ("small", 32),
        ("medium", 40),
        ("large", 48),
    ];

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        // The page slides in. Measured on the way, two boxes read at different moments of it.
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
    }

    [Theory]
    [InlineData(390, 844, 16)]
    [InlineData(1280, 900, 14)]
    public async Task ControlsOfOneSizeAreOneHeight(int width, int height, double smallTextSize)
    {
        await Page.SetViewportSizeAsync(width, height);

        await NavigateAndWaitForBlazorAsync("/components/button");
        var buttonSizes = Page.Locator("main")
            .GetByRole(AriaRole.Heading, new() { Name = "Sizes", Exact = true })
            .Locator("xpath=..");
        await ShouldMatchTheScaleAsync(size => buttonSizes.Locator($".vibe-button-{size}"), "Button");

        await NavigateAndWaitForBlazorAsync("/components/input");
        foreach (var (size, _) in Scale)
        {
            var input = Page.GetByTestId($"input-size-{size}");

            // 16px on a phone, so iOS does not zoom the page when the input takes focus.
            var textSize = await input.Locator("input").EvaluateAsync<double>(
                "element => parseFloat(getComputedStyle(element).fontSize)"
            );
            textSize.ShouldBe(size == "large" ? 16 : smallTextSize, 0.1, $"{size} Input text");
        }

        // The browser draws its own picker inside these, which is taller than a line of text.
        foreach (var id in new[] { "typed-quantity", "typed-due", "typed-starts" })
        {
            var box = Page.Locator($".vibe-input-wrapper:has(#{id})");
            (await HeightOfAsync(box)).ShouldBe(40, 0.5, id);
        }

        // An icon of any size, and an error, leave the box alone.
        var others = Page.Locator(
            "main .vibe-input-wrapper-medium:has(.vibe-input-icon), main .vibe-input-wrapper-medium.vibe-input-has-error"
        );
        (await others.CountAsync()).ShouldBe(4);
        foreach (var box in await others.AllAsync())
        {
            (await HeightOfAsync(box)).ShouldBe(40, 0.5, "Input with an icon or an error");
        }

        await ShouldMatchTheScaleAsync(
            size => Page.GetByTestId($"input-size-{size}").Locator(".vibe-input-wrapper"),
            "Input"
        );
    }

    [Fact]
    public async Task TheInputLabelStaysAboveTheBoxAndThePlaceholderIsAlwaysReadable()
    {
        await NavigateAndWaitForBlazorAsync("/components/input");
        var field = Page.GetByTestId("input-size-medium");
        var input = field.GetByLabel("Medium", new() { Exact = true });

        await ShouldSitAboveAsync(field, "empty");
        (await input.GetAttributeAsync("placeholder")).ShouldBe("Medium input");
        (
            await input.EvaluateAsync<string>(
                "element => getComputedStyle(element, '::placeholder').opacity"
            )
        ).ShouldBe("1", "the placeholder of an unfocused input");

        await input.FocusAsync();
        await ShouldSitAboveAsync(field, "focused");

        await input.FillAsync("Some text");
        await ShouldSitAboveAsync(field, "filled");

        await input.BlurAsync();
        await ShouldSitAboveAsync(field, "filled, without focus");

        // The label points at the input wherever it is drawn.
        await field.Locator("label").ClickAsync();
        await Assertions.Expect(input).ToBeFocusedAsync();
    }

    // Measured as the page is, then again without the height tokens. A project that copied its
    // components in before the tokens existed has a vibe-base.css without them, and updating a
    // component does not refresh that file. The second half leaves the page without its tokens.
    private async Task ShouldMatchTheScaleAsync(Func<string, ILocator> control, string name)
    {
        foreach (var (size, expected) in Scale)
        {
            (await HeightOfAsync(control(size))).ShouldBe(expected, 0.5, $"{size} {name}");
        }

        // "initial" makes a custom property behave as if it was never set.
        var left = await Page.EvaluateAsync<string>(
            """
            () => ['sm', 'md', 'lg'].map(size => {
                const token = `--vibe-control-height-${size}`;
                const before = getComputedStyle(document.documentElement).getPropertyValue(token);
                document.documentElement.style.setProperty(token, 'initial');
                return (before ? 'set' : 'missing') + '>'
                    + getComputedStyle(document.documentElement).getPropertyValue(token);
            }).join(' ')
            """
        );
        left.ShouldBe("set> set> set>", "each height token is there first and gone after");

        foreach (var (size, expected) in Scale)
        {
            (await HeightOfAsync(control(size))).ShouldBe(
                expected,
                0.5,
                $"{size} {name} without the height tokens"
            );
        }
    }

    private static async Task ShouldSitAboveAsync(ILocator field, string state)
    {
        var label = await field.Locator(".vibe-input-label").BoundingBoxAsync();
        var box = await field.Locator(".vibe-input-wrapper").BoundingBoxAsync();
        label.ShouldNotBeNull(state);
        box.ShouldNotBeNull(state);
        ((double)(box.Y - (label.Y + label.Height))).ShouldBe(
            6,
            0.5,
            $"gap between label and box, {state}"
        );
    }

    // Playwright fails the locator when it matches nothing or more than one element, so a renamed
    // class or test id cannot leave a control unmeasured.
    private static async Task<double> HeightOfAsync(ILocator control)
    {
        var box = await control.BoundingBoxAsync();
        box.ShouldNotBeNull();
        return box.Height;
    }
}

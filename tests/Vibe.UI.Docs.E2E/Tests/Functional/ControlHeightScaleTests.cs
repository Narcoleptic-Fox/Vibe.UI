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
        await ShouldMatchTheScaleAsync("Button", size => buttonSizes.Locator($".vibe-button-{size}"));

        await NavigateAndWaitForBlazorAsync("/components/input");
        await TextShouldBeAsync("input-size", smallTextSize);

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

        await ShouldMatchTheScaleAsync("Input", size => Sized("input", size, ".vibe-input-wrapper"));

        await NavigateAndWaitForBlazorAsync("/components/select");
        await TextShouldBeAsync("select-size", smallTextSize);
        await ShouldMatchTheScaleAsync("Select", size => Sized("select", size, ".vibe-select-wrapper"));

        await NavigateAndWaitForBlazorAsync("/components/combobox");
        await TextShouldBeAsync("combobox-size", smallTextSize);
        await ShouldMatchTheScaleAsync("Combobox", size => Sized("combobox", size, ".combobox-trigger"));

        await NavigateAndWaitForBlazorAsync("/components/datepicker");
        await ShouldMatchTheScaleAsync(
            "DatePicker",
            size => Sized("datepicker", size, ".vibe-input-wrapper")
        );
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 900)]
    public async Task BoxesThatGrowWithTheirItemsStartAtTheMediumHeight(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);

        // Measured empty, then with one item, which is taller than the text beside it.
        await NavigateAndWaitForBlazorAsync("/components/tag");
        var tags = Page.Locator("main .tag-input-container");
        await RemoveAllAsync(tags.Locator(".tag-remove"));
        (await HeightOfAsync(tags)).ShouldBe(40, 0.5, "empty TagInput");
        await tags.Locator("input").FillAsync("one");
        await tags.Locator("input").PressAsync("Enter");
        await Assertions.Expect(tags.Locator(".tag-item")).ToHaveCountAsync(1);
        await ShouldBeMediumAsync("TagInput", tags);

        await NavigateAndWaitForBlazorAsync("/components/mentions");
        var mentions = Page.Locator("main .mentions-input-container").First;
        await Assertions.Expect(mentions.Locator(".mention-tag")).ToHaveCountAsync(1);
        (await HeightOfAsync(mentions)).ShouldBe(40, 0.5, "Mentions with one mention");
        await RemoveAllAsync(mentions.Locator(".mention-remove"));
        await ShouldBeMediumAsync("Mentions", mentions);
    }

    [Fact]
    public async Task TheInputLabelStaysAboveTheBoxAndThePlaceholderIsAlwaysReadable()
    {
        await NavigateAndWaitForBlazorAsync("/components/input");
        var field = Page.GetByTestId("input-size-medium");
        var input = field.GetByLabel("Medium", new() { Exact = true });

        await ShouldSitAboveAsync(field, ".vibe-input", "empty");
        (await input.GetAttributeAsync("placeholder")).ShouldBe("Medium input");
        (
            await input.EvaluateAsync<string>(
                "element => getComputedStyle(element, '::placeholder').opacity"
            )
        ).ShouldBe("1", "the placeholder of an unfocused input");

        await input.FocusAsync();
        await ShouldSitAboveAsync(field, ".vibe-input", "focused");

        await input.FillAsync("Some text");
        await ShouldSitAboveAsync(field, ".vibe-input", "filled");

        await input.BlurAsync();
        await ShouldSitAboveAsync(field, ".vibe-input", "filled, without focus");

        // The label points at the input wherever it is drawn.
        await field.Locator("label").ClickAsync();
        await Assertions.Expect(input).ToBeFocusedAsync();
    }

    [Fact]
    public async Task TheSelectLabelStaysAboveTheBox()
    {
        await NavigateAndWaitForBlazorAsync("/components/select");
        var field = Page.GetByTestId("select-size-medium");
        var select = field.GetByLabel("Medium", new() { Exact = true });

        await ShouldSitAboveAsync(field, ".vibe-select", "nothing selected");

        await select.FocusAsync();
        await ShouldSitAboveAsync(field, ".vibe-select", "focused");

        await select.SelectOptionAsync("ca");
        await ShouldSitAboveAsync(field, ".vibe-select", "selected");

        await select.BlurAsync();
        await ShouldSitAboveAsync(field, ".vibe-select", "selected, without focus");

        await field.Locator("label").ClickAsync();
        await Assertions.Expect(select).ToBeFocusedAsync();
    }

    private ILocator Sized(string control, string size, string box) =>
        Page.GetByTestId($"{control}-size-{size}").Locator(box);

    private Task ShouldMatchTheScaleAsync(string name, Func<string, ILocator> control) =>
        ShouldKeepTheirHeightsAsync(
            [.. Scale.Select(step => ($"{step.Size} {name}", control(step.Size), step.Height))]
        );

    private Task ShouldBeMediumAsync(string name, ILocator control) =>
        ShouldKeepTheirHeightsAsync([(name, control, 40)]);

    // Measured as the page is, then again without the height tokens. A project that copied its
    // components in before the tokens existed has a vibe-base.css without them, and updating a
    // component does not refresh that file. The second half leaves the page without its tokens.
    private async Task ShouldKeepTheirHeightsAsync(
        (string Name, ILocator Control, double Height)[] controls
    )
    {
        foreach (var (name, control, expected) in controls)
        {
            (await HeightOfAsync(control)).ShouldBe(expected, 0.5, name);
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

        foreach (var (name, control, expected) in controls)
        {
            (await HeightOfAsync(control)).ShouldBe(
                expected,
                0.5,
                $"{name} without the height tokens"
            );
        }
    }

    // 16px on a phone, so iOS does not zoom the page when the control takes focus.
    private async Task TextShouldBeAsync(string testId, double smallTextSize)
    {
        foreach (var (size, _) in Scale)
        {
            var textSize = await Page.GetByTestId($"{testId}-{size}")
                .Locator("input, select")
                .EvaluateAsync<double>("element => parseFloat(getComputedStyle(element).fontSize)");
            textSize.ShouldBe(
                size == "large" ? 16 : smallTextSize,
                0.1,
                $"{testId}-{size} text size"
            );
        }
    }

    private static async Task RemoveAllAsync(ILocator removeButtons)
    {
        for (var left = await removeButtons.CountAsync(); left > 0; left--)
        {
            await removeButtons.First.ClickAsync();
            await Assertions.Expect(removeButtons).ToHaveCountAsync(left - 1);
        }
    }

    private static async Task ShouldSitAboveAsync(ILocator field, string control, string state)
    {
        var label = await field.Locator($"{control}-label").BoundingBoxAsync();
        var box = await field.Locator($"{control}-wrapper").BoundingBoxAsync();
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

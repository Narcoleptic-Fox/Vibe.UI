using Microsoft.AspNetCore.Components.Forms;
using Vibe.UI.Tests.Components.Fixtures;

namespace Vibe.UI.Tests.Components.Form;

/// <summary>
/// A combobox that takes free text is a text box with suggestions, like the Owner of a CRISP item:
/// what the user leaves in the box is the value. A combobox that does not take it goes back to
/// showing its value when focus leaves, so the box and the model never disagree.
/// </summary>
public class ComboboxFreeTextTests : TestBase
{
    private readonly List<object?> reported = [];

    private static List<ComboboxOption<string>> Owners(params string[] names) =>
        names.Select(name => new ComboboxOption<string> { Label = name, Value = name }).ToList();

    private IRenderedComponent<Combobox<TValue>> RenderBox<TValue>(
        TValue? value,
        List<ComboboxOption<TValue>> options,
        bool freeText = true,
        Action<ComponentParameterCollectionBuilder<Combobox<TValue>>>? more = null
    ) =>
        Render<Combobox<TValue>>(parameters =>
        {
            parameters
                .Add(p => p.Value, value)
                .Add(p => p.Options, options)
                .Add(p => p.AllowFreeText, freeText)
                .Add(p => p.ValueChanged, changed => reported.Add(changed));
            more?.Invoke(parameters);
        });

    private static string? Text<TValue>(IRenderedComponent<Combobox<TValue>> cut) =>
        cut.Find("input").GetAttribute("value");

    // === Leaving the box ===

    [Fact]
    public void Text_left_in_the_box_is_the_value()
    {
        var cut = RenderBox<string>(null, Owners("Ana Silva"));

        cut.Find("input").Focus();
        cut.Find("input").Input("Dana");
        reported.ShouldBeEmpty("half a name is not a value yet");
        cut.Find("input").Blur();

        reported.ShouldBe(["Dana"]);
        Text(cut).ShouldBe("Dana");
        cut.FindAll(".combobox-content").ShouldBeEmpty();
    }

    [Fact]
    public void The_start_of_an_option_is_not_that_option()
    {
        var cut = RenderBox<string>(null, Owners("Annabel"));

        cut.Find("input").Input("Ann");
        cut.Find("input").Blur();

        reported.ShouldBe(["Ann"]);
    }

    [Fact]
    public void Typing_the_label_of_an_option_reports_the_value_of_that_option()
    {
        var cut = RenderBox<int?>(null, [new() { Label = "Ten", Value = 10 }]);

        cut.Find("input").Input("Ten");
        cut.Find("input").Blur();

        reported.ShouldBe([10]);
    }

    [Fact]
    public void Leaving_the_box_untouched_reports_nothing()
    {
        var cut = RenderBox("Dana", Owners("Ana Silva"));

        cut.Find("input").Focus();
        cut.Find("input").Blur();

        reported.ShouldBeEmpty();
        Text(cut).ShouldBe("Dana");
    }

    [Fact]
    public void Text_is_reported_once_when_enter_is_followed_by_leaving()
    {
        var cut = RenderBox<string>(null, Owners("Ana Silva"));

        cut.Find("input").Input("Dana");
        cut.Find("input").KeyDown("Enter");
        cut.Find("input").Blur();

        reported.ShouldBe(["Dana"]);
    }

    [Fact]
    public void Text_that_is_not_a_value_gives_way_to_the_value_the_box_has()
    {
        var cut = RenderBox(25, [new() { Label = "25", Value = 25 }]);

        cut.Find("input").Input("abc");
        cut.Find("input").Blur();

        reported.ShouldBeEmpty();
        Text(cut).ShouldBe("25");
    }

    [Fact]
    public void A_decimal_comma_is_not_read_as_a_thousands_separator()
    {
        var cut = RenderBox(2m, [new() { Label = "Two", Value = 2m }]);

        cut.Find("input").Input("1,5");
        cut.Find("input").Blur();

        reported.ShouldBeEmpty("the invariant culture would make it 15");
        Text(cut).ShouldBe("Two");
    }

    [Fact]
    public void A_comma_in_text_is_kept()
    {
        var cut = RenderBox<string>(null, Owners());

        cut.Find("input").Input("Silva, Ana");
        cut.Find("input").Blur();

        reported.ShouldBe(["Silva, Ana"]);
    }

    [Fact]
    public void Text_that_matches_nothing_closes_the_list_and_matching_text_opens_it_again()
    {
        var cut = RenderBox<string>(null, Owners("Ana Silva"));

        cut.Find("input").Input("Dana");
        cut.FindAll(".combobox-content").ShouldBeEmpty();
        cut.Find("input").GetAttribute("aria-expanded").ShouldBe("false");

        cut.Find("input").Input("ana");
        cut.FindAll(".combobox-option").Count.ShouldBe(1);
        cut.Find("input").GetAttribute("aria-expanded").ShouldBe("true");
    }

    // === Emptying ===

    [Fact]
    public void Emptying_the_box_clears_a_string()
    {
        var cut = RenderBox("Dana", Owners("Ana Silva"));

        cut.Find("input").Input("");
        cut.Find("input").Blur();

        reported.ShouldBe([null]);
        Text(cut).ShouldBe("");
    }

    [Fact]
    public void Blanks_count_as_an_empty_box()
    {
        var cut = RenderBox("Dana", Owners("Ana Silva"));

        cut.Find("input").Input("  ");
        cut.Find("input").Blur();

        reported.ShouldBe([null]);
        Text(cut).ShouldBe("");
    }

    [Fact]
    public void Clearable_false_brings_the_text_back()
    {
        var cut = RenderBox("Dana", Owners("Ana Silva"), more: p => p.Add(x => x.Clearable, false));

        cut.Find("input").Input("");
        cut.Find("input").Blur();

        reported.ShouldBeEmpty();
        Text(cut).ShouldBe("Dana");
    }

    // === Enter ===

    [Fact]
    public void Enter_takes_the_text_and_not_the_option_it_matches_part_of()
    {
        var cut = RenderBox<string>(null, Owners("Annabel"));

        cut.Find("input").Input("Ann");
        cut.FindAll(".combobox-option").Count.ShouldBe(1, "the suggestion is still offered");
        cut.FindAll(".combobox-option.highlighted").ShouldBeEmpty();
        cut.Find("input").KeyDown("Enter");

        reported.ShouldBe(["Ann"]);
        cut.FindAll(".combobox-content").ShouldBeEmpty();
    }

    [Fact]
    public void Enter_takes_the_option_the_arrow_keys_moved_to()
    {
        var cut = RenderBox<string>(null, Owners("Annabel", "Hannah"));

        cut.Find("input").Input("Ann");
        cut.Find("input").KeyDown("ArrowDown");
        cut.Find("input").KeyDown("ArrowDown");
        cut.Find("input").KeyDown("Enter");

        reported.ShouldBe(["Hannah"]);
    }

    [Fact]
    public void A_pointer_resting_on_the_list_does_not_choose_for_enter()
    {
        var cut = RenderBox<string>(null, Owners("Annabel"));

        cut.Find("input").Input("Ann");
        cut.Find(".combobox-option").MouseEnter();
        cut.Find("input").KeyDown("Enter");

        reported.ShouldBe(["Ann"]);
    }

    // === The page rendering again ===

    [Fact]
    public void Suggestions_that_arrive_late_leave_the_typed_text_alone()
    {
        var cut = RenderBox<string>(null, Owners());

        cut.Find("input").Input("Dan");
        cut.Render(p => p.Add(x => x.Options, Owners("Dana", "Ana Silva")));

        Text(cut).ShouldBe("Dan");
        cut.FindAll(".combobox-option").Select(o => o.TextContent.Trim()).ShouldBe(["Dana"]);
    }

    [Fact]
    public void Options_that_arrive_late_name_the_value_when_nothing_was_typed()
    {
        var cut = RenderBox(10, new List<ComboboxOption<int>>(), freeText: false);
        Text(cut).ShouldBe("");

        cut.Render(p => p.Add(x => x.Options, new List<ComboboxOption<int>> { new() { Label = "Ten", Value = 10 } }));

        Text(cut).ShouldBe("Ten");
    }

    // === Without free text ===

    [Fact]
    public void Without_free_text_leaving_the_box_shows_the_value_again()
    {
        var cut = RenderBox("Ana Silva", Owners("Ana Silva", "Kenji Mori"), freeText: false);

        cut.Find("input").Focus();
        cut.Find("input").Input("Ken");
        cut.Find("input").Blur();

        reported.ShouldBeEmpty();
        Text(cut).ShouldBe("Ana Silva");
        cut.FindAll(".combobox-content").ShouldBeEmpty();
    }

    [Fact]
    public void A_click_on_the_focused_box_opens_the_list_again()
    {
        var cut = RenderBox("Ana Silva", Owners("Ana Silva", "Kenji Mori"), freeText: false);

        cut.Find("input").Focus();
        cut.Find("input").KeyDown("Escape");
        cut.Find("input").Click();

        cut.FindAll(".combobox-option").Count.ShouldBe(2);
    }

    // === In a form over an init-only command ===

    [Fact]
    public void An_owner_typed_and_tabbed_out_of_reaches_the_command_and_the_form()
    {
        var command = new UpdateStock { Name = "Bolt", Quantity = 4 };
        var page = Render<InitOnlyRecordFixture>(p => p
            .Add(f => f.Command, command)
            .Add(f => f.OwnerIsFreeText, true));

        page.Find("#owner").Input("Dana");
        page.Find("#owner").Blur();
        page.Find("form").Submit();

        command.Owner.ShouldBe("Dana");
        page.Instance.Submission!.IsModified(new FieldIdentifier(command, nameof(command.Owner))).ShouldBeTrue();
    }
}

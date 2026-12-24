using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace Vibe.UI.Tests.Components.DataDisplay;

/// <summary>
/// The read-only counterpart of PropertyInput: the label and format come from the property, and
/// the value is shown in the words its input would use.
/// </summary>
public class PropertyValueTests : TestBase
{
    public enum Stage
    {
        Draft,
        InReview,
    }

    [Flags]
    public enum Days
    {
        None = 0,
        Mon = 1,
        Tue = 2,
    }

    /// <summary>Shaped like a CRISP model: an init-only record.</summary>
    public sealed record Item
    {
        public string Name { get; init; } = "Bolt";
        public string? Description { get; init; }
        public string? OwnerName { get; init; }
        public bool IsActive { get; init; }
        public bool? Shipped { get; init; }
        public Stage Stage { get; init; }
        public Days Days { get; init; }
        public int Quantity { get; init; }

        [DisplayFormat(DataFormatString = "{0:0.00} kg")]
        public decimal? Weight { get; init; }

        [Display(Name = "First seen")]
        [DataType(DataType.Date)]
        public System.DateTime CreatedOn { get; init; } = new(2026, 12, 24, 13, 5, 0);

        [DataType(DataType.Password)]
        public string Secret { get; init; } = "hunter2";

        public string Summary => $"{Quantity} x {Name}";
    }

    public PropertyValueTests() => CultureInfo.CurrentCulture = new CultureInfo("en-US");

    private IRenderedComponent<PropertyValue<TValue>> Show<TValue>(
        Expression<Func<TValue>> property,
        Action<ComponentParameterCollectionBuilder<PropertyValue<TValue>>>? more = null
    ) =>
        Render<PropertyValue<TValue>>(parameters =>
        {
            parameters.Add(p => p.For, property);
            more?.Invoke(parameters);
        });

    private static string Label<TValue>(IRenderedComponent<PropertyValue<TValue>> cut) =>
        cut.Find("dl > dt").TextContent;

    private static string Value<TValue>(IRenderedComponent<PropertyValue<TValue>> cut) =>
        cut.Find("dl > dd").TextContent;

    [Fact]
    public void The_label_comes_from_the_property_and_the_line_can_override_it()
    {
        var item = new Item { OwnerName = "Dana" };

        Label(Show(() => item.OwnerName)).ShouldBe("Owner name");
        Label(Show(() => item.CreatedOn)).ShouldBe("First seen");
        Label(Show(() => item.OwnerName, p => p.Add(x => x.Label, "Kept by"))).ShouldBe("Kept by");
        Label(Show(() => item.OwnerName, p => p.Add(x => x.Label, " "))).ShouldBe("Owner name");
    }

    [Fact]
    public void A_property_with_no_setter_can_be_shown()
    {
        var item = new Item { Quantity = 3 };

        Value(Show(() => item.Summary)).ShouldBe("3 x Bolt");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Nothing_to_show_is_said_and_not_left_blank(string? description)
    {
        var item = new Item { Description = description };

        Value(Show(() => item.Description)).ShouldBe("—");
        Value(Show(() => item.Description, p => p.Add(x => x.EmptyText, "None"))).ShouldBe("None");
    }

    [Fact]
    public void Zero_and_no_are_values()
    {
        var item = new Item();

        Value(Show(() => item.Quantity)).ShouldBe("0");
        Value(Show(() => item.IsActive)).ShouldBe("No");
        Value(Show(() => item.Shipped)).ShouldBe("—");
    }

    [Fact]
    public void A_bool_is_yes_or_no_and_an_enum_is_words()
    {
        var item = new Item { IsActive = true, Shipped = false, Stage = Stage.InReview };

        Value(Show(() => item.IsActive)).ShouldBe("Yes");
        Value(Show(() => item.Shipped)).ShouldBe("No");
        Value(Show(() => item.Stage)).ShouldBe("In review");
    }

    [Fact]
    public void Combined_flags_are_listed_as_dotnet_lists_them()
    {
        var item = new Item { Days = Days.Mon | Days.Tue };

        Value(Show(() => item.Days)).ShouldBe("Mon, Tue");
    }

    [Fact]
    public void The_format_comes_from_the_property_and_the_line_can_override_it()
    {
        var item = new Item { Weight = 1.5m };

        Value(Show(() => item.Weight)).ShouldBe("1.50 kg");
        Value(Show(() => item.Weight, p => p.Add(x => x.Format, "0.0"))).ShouldBe("1.5");
    }

    [Fact]
    public void A_date_is_shown_without_the_time_and_in_the_users_culture()
    {
        var item = new Item();

        Value(Show(() => item.CreatedOn)).ShouldBe("12/24/2026");

        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        Value(Show(() => item.CreatedOn)).ShouldBe("24.12.2026");
    }

    [Fact]
    public void A_password_is_never_written_to_the_page()
    {
        var item = new Item();

        var cut = Show(() => item.Secret, p => p.Add(x => x.Format, "{0}"));

        cut.Markup.ShouldNotContain("hunter2");
        Value(cut).ShouldBe("••••••••");
    }

    [Fact]
    public void Content_draws_the_typed_value_and_is_not_asked_when_there_is_none()
    {
        RenderFragment<bool?> badge = shipped =>
            builder => builder.AddMarkupContent(0, $"<b>{(shipped!.Value ? "Sent" : "Waiting")}</b>");
        var sent = new Item { Shipped = true };
        var unknown = new Item();

        Show(() => sent.Shipped, p => p.Add(x => x.ChildContent, badge)).Find("dd > b").TextContent.ShouldBe("Sent");
        Value(Show(() => unknown.Shipped, p => p.Add(x => x.ChildContent, badge))).ShouldBe("—");
    }

    [Fact]
    public void Rendering_again_shows_the_model_the_page_has_now()
    {
        var item = new Item { Name = "Bolt" };
        var cut = Show(() => item.Name);

        item = new Item { Name = "Washer" };
        cut.Render(p => p.Add(x => x.For, () => item.Name));

        Value(cut).ShouldBe("Washer");
    }

    [Fact]
    public void Attributes_and_class_go_on_the_list()
    {
        var item = new Item();

        var list = Show(() => item.Name, p => p.Add(x => x.Class, "wide").AddUnmatched("id", "name")).Find("dl#name");

        list.ClassList.ShouldBe(["vibe-property-value", "wide"]);
    }

    [Fact]
    public void Without_a_property_it_says_what_is_missing()
    {
        Should.Throw<InvalidOperationException>(() => Render<PropertyValue<string>>())
            .Message.ShouldContain("For");
    }
}

using Microsoft.Extensions.DependencyInjection;
using Vibe.UI.Metadata;
using Item = Vibe.UI.Tests.Components.DataGrid.VibeColumnFixture.Item;

namespace Vibe.UI.Tests.Components.DataGrid;

/// <summary>
/// B3.3: a column says which property it shows, and its title and format come from the same
/// metadata a form field's label comes from. The columns are, in order: name, stock, weight,
/// units on order, code, the maker's name (a nested value) and a sum.
/// </summary>
public class VibeColumnTests : TestBase
{
    private const int Name = 0;
    private const int Stock = 1;
    private const int Weight = 2;
    private const int OnOrder = 3;
    private const int Code = 4;
    private const int MakerName = 5;
    private const int Sum = 6;

    private IRenderedComponent<VibeColumnFixture> page = default!;

    private void RenderPage(string? stockTitle = null, string? stockFormat = null)
    {
        page = Render<VibeColumnFixture>(p =>
            p.Add(f => f.StockTitle, stockTitle).Add(f => f.StockFormat, stockFormat)
        );
        page.WaitForAssertion(() => page.FindAll("tbody tr[aria-rowindex]").Count.ShouldBe(2));
    }

    private string Title(int column) => page.FindAll("thead th")[column].TextContent.Trim();

    private string Cell(int row, int column) =>
        page.FindAll("tbody tr[aria-rowindex]")[row]
            .QuerySelectorAll("td")[column]
            .TextContent.Trim();

    private string LabelOf(string fieldId) =>
        page.Find($"#{fieldId} label span").TextContent.Trim();

    // ---- Titles ----

    [Fact]
    public void A_title_comes_from_the_propertys_attribute()
    {
        RenderPage();

        Title(Name).ShouldBe("Part name");
    }

    [Fact]
    public void With_nothing_written_a_title_is_worked_out_from_the_propertys_name()
    {
        RenderPage();

        // QuickGrid alone would show the name as it is spelled in code: UnitsOnOrder.
        Title(OnOrder).ShouldBe("Units on order");
    }

    [Fact]
    public void A_profile_outranks_the_attribute_and_the_name()
    {
        Services.AddVibeMetadata(m =>
            m.Model<Item>(item =>
            {
                item.Property(x => x.Name).Label("Part");
                item.Property(x => x.UnitsOnOrder).Label("Ordered");
            })
        );

        RenderPage();

        Title(Name).ShouldBe("Part");
        Title(OnOrder).ShouldBe("Ordered");
    }

    [Fact]
    public void A_title_written_on_the_column_wins_and_goes_on_winning()
    {
        RenderPage(stockTitle: "In stock");
        Title(Stock).ShouldBe("In stock");

        // A second render with the same title, then with another: not once only.
        page.Render(p => p.Add(f => f.StockTitle, "On hand"));
        Title(Stock).ShouldBe("On hand");
    }

    [Fact]
    public void A_column_whose_title_is_taken_away_goes_back_to_the_metadata()
    {
        RenderPage(stockTitle: "In stock");

        page.Render(p => p.Add(f => f.StockTitle, null));

        // Not "Stock", the property's name, which is what QuickGrid falls back to by itself.
        Title(Stock).ShouldBe("Stock level");
    }

    [Theory]
    [InlineData("name-field", Name)]
    [InlineData("on-order-field", OnOrder)]
    public void A_column_and_a_form_field_over_one_property_are_named_alike(
        string fieldId,
        int column
    )
    {
        RenderPage();

        Title(column).ShouldBe(LabelOf(fieldId));
    }

    [Fact]
    public void They_are_named_alike_when_the_name_comes_from_a_profile_too()
    {
        Services.AddVibeMetadata(m =>
            m.Model<Item>(item => item.Property(x => x.Name).Label("Part"))
        );

        RenderPage();

        LabelOf("name-field").ShouldBe("Part");
        Title(Name).ShouldBe(LabelOf("name-field"));
    }

    [Fact]
    public void Sorting_asks_the_provider_by_the_propertys_name_not_by_the_title()
    {
        RenderPage();

        page.Find("thead button.col-title").TextContent.Trim().ShouldBe("Part name");
        page.Find("thead button.col-title").Click();

        page.WaitForAssertion(() => page.Instance.Requests.Count.ShouldBe(2));
        page.Instance.Requests[^1].SortBy.ShouldBe(nameof(Item.Name));
    }

    // ---- Formats ----

    [Fact]
    public void A_format_from_the_attribute_is_applied()
    {
        RenderPage();

        Cell(0, Stock).ShouldBe("007");
        Cell(1, Stock).ShouldBe("040");
    }

    [Fact]
    public void Text_around_the_placeholder_is_kept_and_a_missing_value_shows_nothing()
    {
        RenderPage();

        Cell(0, Weight).ShouldBe("03 kg");
        // Not " kg": there is no value to give a unit to.
        Cell(1, Weight).ShouldBeEmpty();
    }

    [Fact]
    public void A_plain_format_from_a_profile_is_applied()
    {
        Services.AddVibeMetadata(m =>
            m.Model<Item>(item => item.Property(x => x.UnitsOnOrder).Format("0000"))
        );

        RenderPage();

        Cell(0, OnOrder).ShouldBe("0012");
    }

    [Fact]
    public void A_number_format_on_text_is_ignored_and_the_page_is_drawn()
    {
        // Handed to QuickGrid's own Format, this throws when the grid renders.
        RenderPage();

        Cell(0, Code).ShouldBe("B7");
    }

    [Fact]
    public void A_format_written_on_the_column_wins()
    {
        RenderPage(stockFormat: "00000");

        Cell(0, Stock).ShouldBe("00007");
    }

    // ---- Rows that go somewhere (B3.4). What the link does is a browser's to show: the
    // compatibility tests click it. These say what is written. ----

    [Fact]
    public void Given_an_address_a_cell_is_a_link_to_it_named_by_the_cells_text()
    {
        page = Render<VibeColumnFixture>(p => p.Add(f => f.NameHref, item => $"/items/{item.Name}"));
        page.WaitForAssertion(() => page.FindAll("tbody tr[aria-rowindex]").Count.ShouldBe(2));

        var link = page.FindAll("tbody tr[aria-rowindex]")[0].QuerySelectorAll("td")[Name].QuerySelector("a");
        link.ShouldNotBeNull();
        link.GetAttribute("href").ShouldBe("/items/Bolt");
        link.ClassList.ShouldContain("vibe-grid-row-link");
        link.TextContent.Trim().ShouldBe("Bolt");
        // Nothing else that could make it a script's link and not a browser's.
        link.Attributes.Select(a => a.Name).Order().ShouldBe(["class", "href"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void A_row_given_no_address_keeps_plain_text(string? nowhere)
    {
        page = Render<VibeColumnFixture>(p =>
            p.Add(f => f.NameHref, item => item.Name == "Nut" ? nowhere : "/items/bolt")
        );
        page.WaitForAssertion(() => page.FindAll("tbody tr[aria-rowindex]").Count.ShouldBe(2));

        page.FindAll("tbody tr[aria-rowindex]")[0].QuerySelectorAll("a").Length.ShouldBe(1);
        page.FindAll("tbody tr[aria-rowindex]")[1].QuerySelectorAll("a").Length.ShouldBe(0);
        Cell(1, Name).ShouldBe("Nut");
    }

    [Fact]
    public void A_link_holds_the_formatted_text_of_a_formatted_column()
    {
        page = Render<VibeColumnFixture>(p => p.Add(f => f.StockHref, item => "/stock"));
        page.WaitForAssertion(() => page.FindAll("tbody tr[aria-rowindex]").Count.ShouldBe(2));

        page.FindAll("tbody tr[aria-rowindex]")[0].QuerySelectorAll("td")[Stock].QuerySelector("a")!.TextContent
            .Trim()
            .ShouldBe("007");
    }

    [Fact]
    public void With_no_address_given_no_cell_is_a_link()
    {
        RenderPage();

        page.FindAll("tbody a").ShouldBeEmpty();
    }

    [Fact]
    public void The_grids_stylesheet_stretches_the_class_the_column_writes()
    {
        // The name is in two files: the column writes it and the grid's stylesheet lays it over
        // the row. Renamed in one only, every row link would shrink to its text.
        string css = File.ReadAllText(
            Path.Combine(
                RepositoryRoot(),
                "src", "Vibe.UI", "Components", "DataDisplay", "VibeGrid.razor.css"
            )
        );

        VibeColumn<Item, string>.RowLinkClass.ShouldBe("vibe-grid-row-link");
        css.ShouldContain($".{VibeColumn<Item, string>.RowLinkClass}::after");
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Vibe.slnx")))
        {
            folder = folder.Parent;
        }

        return folder.ShouldNotBeNull().FullName;
    }

    // ---- Columns over something that is not a property of the row ----

    [Fact]
    public void A_nested_value_and_a_sum_are_ordinary_columns()
    {
        RenderPage();

        // QuickGrid's own rule: the last member's name, or no title at all.
        Title(MakerName).ShouldBe("Name");
        Title(Sum).ShouldBeEmpty();
        Cell(0, MakerName).ShouldBe("Acme");
        Cell(0, Sum).ShouldBe("19");
    }
}

/// <summary>
/// A host with no metadata chain still gets columns: they behave as QuickGrid's own. The chain is
/// asked for, not injected, because an injected service that is missing fails the component.
/// </summary>
public class VibeColumnWithoutMetadataTests : BunitContext
{
    [Fact]
    public void Without_the_metadata_service_a_column_is_a_plain_property_column()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.GetService<IPropertyMetadataResolver>().ShouldBeNull();

        var page = Render<VibeGrid<Item>>(p =>
            p.Add(
                    g => g.ItemsProvider,
                    _ =>
                        ValueTask.FromResult(
                            new VibeGridPage<Item>(
                                [
                                    new Item
                                    {
                                        Name = "Bolt",
                                        Stock = 7,
                                        UnitsOnOrder = 12,
                                    },
                                ],
                                1
                            )
                        )
                )
                .Add<VibeColumn<Item, int>>(
                    g => g.ChildContent,
                    column => column.Add(c => c.Property, item => item.UnitsOnOrder)
                )
        );
        page.WaitForAssertion(() => page.FindAll("tbody tr[aria-rowindex]").Count.ShouldBe(1));

        page.Find("thead th").TextContent.Trim().ShouldBe("UnitsOnOrder");
        page.Find("tbody td").TextContent.Trim().ShouldBe("12");
    }
}

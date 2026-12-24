using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Vibe.UI.Components;
using Row = Vibe.UI.Tests.Components.DataGrid.VibeGridFeaturesFixture.Row;

namespace Vibe.UI.Tests.Components.DataGrid;

/// <summary>
/// What a list page asks of the grid beyond its rows: a choice of page size, a toolbar, a header
/// that stays in place, columns the user can resize, cells the page draws, and a page of rows
/// made from any sequence. What the script and the stylesheet do is tested in a browser.
/// </summary>
public class VibeGridFeaturesTests : GridTestBase
{
    private const string Script = "./_content/Vibe.UI/js/vibe-grid.js";

    private IRenderedComponent<VibeGridFeaturesFixture> page = default!;

    private List<VibeGridRequest> Requests => page.Instance.Requests;

    private void RenderPage(
        Action<ComponentParameterCollectionBuilder<VibeGridFeaturesFixture>>? set = null
    )
    {
        page = Render<VibeGridFeaturesFixture>(p => set?.Invoke(p));
        page.WaitForAssertion(() => DataRows().Count.ShouldBeGreaterThan(0));
    }

    private IReadOnlyList<IElement> DataRows() => page.FindAll("tbody tr[aria-rowindex]");

    private string FirstCell() => DataRows()[0].QuerySelector("td")!.TextContent.Trim();

    private IElement SizeChoice() => page.Find(".vibe-grid-page-size select");

    private string[] SizesOffered() =>
        SizeChoice()
            .QuerySelectorAll("option")
            .Select(option => option.TextContent.Trim())
            .ToArray();

    private void GoToPage(string label) =>
        page.FindAll(".vibe-grid-pager nav button")
            .First(button => button.TextContent.Trim() == label)
            .Click();

    // ---- Page size ----

    [Fact]
    public void Without_options_there_is_no_choice_of_page_size()
    {
        RenderPage();

        page.FindAll(".vibe-grid-page-size").ShouldBeEmpty();
    }

    [Fact]
    public void Choosing_a_page_size_asks_once_and_tells_the_page()
    {
        RenderPage(p => p.Add(f => f.PageSizeOptions, [10, 25, 50]));
        SizeChoice().GetAttribute("aria-label").ShouldBe("Rows per page");
        SizesOffered().ShouldBe(["10 per page", "25 per page", "50 per page"]);

        SizeChoice().Change("25");
        page.WaitForAssertion(() => DataRows().Count.ShouldBe(25));
        page.Find("#poke").Click();

        Requests.Count.ShouldBe(2);
        Requests[1].PageSize.ShouldBe(25);
        page.Instance.ChosenSizes.ShouldBe([25]);

        // The page said 10 again when it rendered. That is not a new size, so the choice stands.
        DataRows().Count.ShouldBe(25);
        SizeChoice().GetAttribute("value").ShouldBe("25");
    }

    [Fact]
    public void Choosing_a_page_size_asks_once_when_the_page_binds_it()
    {
        RenderPage(p => p.Add(f => f.PageSizeOptions, [10, 25]).Add(f => f.Bound, true));
        GoToPage("4");
        page.WaitForAssertion(() => FirstCell().ShouldBe("Row 31 (31)"));

        SizeChoice().Change("25");
        page.WaitForAssertion(() => DataRows().Count.ShouldBe(25));
        page.Find("#poke").Click();

        // Row 31 was at the top. It is on the second page of 25, and that is the page shown.
        Requests.Count.ShouldBe(3);
        Requests[2].Page.ShouldBe(1);
        FirstCell().ShouldBe("Row 26 (26)");
        page.Find(".vibe-grid-pager [aria-current=\"page\"]").TextContent.Trim().ShouldBe("2");
    }

    [Fact]
    public void A_size_that_shows_everything_leaves_the_choice_and_takes_the_paginator()
    {
        RenderPage(p => p.Add(f => f.PageSizeOptions, [10, 100]));

        SizeChoice().Change("100");
        page.WaitForAssertion(() => DataRows().Count.ShouldBe(95));

        page.FindAll(".vibe-grid-pager nav").ShouldBeEmpty();
        SizeChoice().Change("10");
        page.WaitForAssertion(() => DataRows().Count.ShouldBe(10));
    }

    [Fact]
    public void The_size_in_use_is_offered_and_sizes_that_make_no_sense_are_not()
    {
        RenderPage(p => p.Add(f => f.PageSize, 15).Add(f => f.PageSizeOptions, [50, 0, 25, 25, -5]));

        SizesOffered().ShouldBe(["15 per page", "25 per page", "50 per page"]);
    }

    [Fact]
    public void Only_a_size_that_is_offered_can_be_chosen()
    {
        RenderPage(p => p.Add(f => f.PageSizeOptions, [10, 25]));

        SizeChoice().Change("1000000");
        page.Find("#poke").Click();

        Requests.Count.ShouldBe(1);
        page.Instance.ChosenSizes.ShouldBeEmpty();
        DataRows().Count.ShouldBe(10);
    }

    [Fact]
    public void A_size_the_page_changes_is_taken_even_after_the_user_chose_one()
    {
        RenderPage(p => p.Add(f => f.PageSizeOptions, [10, 25, 50]));
        SizeChoice().Change("25");
        page.WaitForAssertion(() => DataRows().Count.ShouldBe(25));

        page.Render(p => p.Add(f => f.PageSize, 50));

        page.WaitForAssertion(() => DataRows().Count.ShouldBe(50));
        SizeChoice().GetAttribute("value").ShouldBe("50");
    }

    // ---- Toolbar ----

    [Fact]
    public void The_toolbar_is_above_the_table_and_outside_what_scrolls()
    {
        RenderPage(p => p.Add(f => f.WithToolbar, true));

        IElement grid = page.Find(".vibe-grid");
        grid.FirstElementChild!.ClassName.ShouldBe("vibe-grid-toolbar");
        grid.FirstElementChild.QuerySelector("#add").ShouldNotBeNull();
    }

    [Fact]
    public void Without_a_toolbar_there_is_no_room_kept_for_one()
    {
        RenderPage();

        page.FindAll(".vibe-grid-toolbar").ShouldBeEmpty();
    }

    // ---- Fixed header ----

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Without_a_height_the_box_is_as_it_was_and_no_script_is_loaded(string? height)
    {
        RenderPage(p => p.Add(f => f.MaxHeight, height));

        IElement box = page.Find(".vibe-grid-scroll");
        box.ClassName.ShouldBe("vibe-grid-scroll");
        box.HasAttribute("style").ShouldBeFalse();

        GoToPage("2");
        page.WaitForAssertion(() => FirstCell().ShouldBe("Row 11 (11)"));
        // QuickGrid loads a script of its own.
        JSInterop.Invocations["import"].ShouldAllBe(call => !Equals(call.Arguments[0], Script));
    }

    [Fact]
    public void With_a_height_a_new_page_starts_at_its_first_row()
    {
        BunitJSModuleInterop script = JSInterop.SetupModule(Script);
        script.Mode = JSRuntimeMode.Loose;
        RenderPage(p => p.Add(f => f.MaxHeight, "20rem"));

        IElement box = page.Find(".vibe-grid-scroll");
        box.ClassList.ShouldContain("vibe-grid-fixed-header");
        box.GetAttribute("style").ShouldBe("max-height: 20rem");
        // The first page is at its top already.
        script.Invocations["scrollToTop"].ShouldBeEmpty();

        GoToPage("2");
        page.WaitForAssertion(() => script.Invocations["scrollToTop"].Count.ShouldBe(1));

        // Something else on the page changing is no reason to lose one's place.
        page.Find("#poke").Click();
        script.Invocations["scrollToTop"].Count.ShouldBe(1);
    }

    [Fact]
    public async Task Refreshing_the_page_on_screen_keeps_the_place_in_it()
    {
        BunitJSModuleInterop script = JSInterop.SetupModule(Script);
        script.Mode = JSRuntimeMode.Loose;
        RenderPage(p => p.Add(f => f.MaxHeight, "20rem"));

        await page.InvokeAsync(() => page.Instance.Grid.RefreshAsync());

        Requests.Count.ShouldBe(2);
        script.Invocations["scrollToTop"].ShouldBeEmpty();
    }

    // ---- Column widths ----

    [Fact]
    public async Task Resizing_is_set_up_once_renamed_and_taken_down_with_the_grid()
    {
        BunitJSModuleInterop script = JSInterop.SetupModule(Script);
        BunitJSModuleInterop resizing = SetUpResizing(script);
        RenderPage(p => p.Add(f => f.ResizableColumns, true));
        page.Find("#poke").Click();

        JSRuntimeInvocation call = script.Invocations["enableColumnResizing"].ShouldHaveSingleItem();
        call.Arguments[2].ShouldBe("Resize {0}");
        // Before the table: only there can the handles stay with a header that does.
        page.Find(".vibe-grid-scroll").FirstElementChild!.ClassName.ShouldBe("vibe-grid-resizers");

        page.Render(p => p.Add(f => f.ResizeLabel, "Width of {0}"));
        page.WaitForAssertion(() =>
            resizing.Invocations["setLabel"].ShouldHaveSingleItem().Arguments[0].ShouldBe("Width of {0}")
        );

        await DisposeComponentsAsync();
        resizing.Invocations["dispose"].Count.ShouldBe(1);
    }

    [Fact]
    public void Resizing_switched_off_takes_the_handles_away()
    {
        BunitJSModuleInterop script = JSInterop.SetupModule(Script);
        BunitJSModuleInterop resizing = SetUpResizing(script);
        RenderPage(p => p.Add(f => f.ResizableColumns, true));

        page.Render(p => p.Add(f => f.ResizableColumns, false));

        page.WaitForAssertion(() => resizing.Invocations["dispose"].Count.ShouldBe(1));
        page.FindAll(".vibe-grid-resizers").ShouldBeEmpty();
    }

    [Fact]
    public void A_script_that_fails_does_not_cost_the_rows()
    {
        JSInterop
            .SetupModule(Script)
            .SetupVoid("scrollToTop", _ => true)
            .SetException(new Microsoft.JSInterop.JSException("Failed."));

        RenderPage(p => p.Add(f => f.MaxHeight, "20rem"));
        GoToPage("2");

        page.WaitForAssertion(() => FirstCell().ShouldBe("Row 11 (11)"));
    }

    // What the script hands back, which is an object with methods, as a module is.
    private static BunitJSModuleInterop SetUpResizing(BunitJSModuleInterop script)
    {
        script.Mode = JSRuntimeMode.Loose;
        BunitJSModuleInterop resizing = script.SetupModule(call =>
            call.Identifier == "enableColumnResizing"
        );
        resizing.Mode = JSRuntimeMode.Loose;
        return resizing;
    }

    // ---- Cells the page draws ----

    [Fact]
    public void A_column_with_content_draws_it_and_keeps_its_title_and_sort()
    {
        RenderPage();

        DataRows()[0].QuerySelector("td strong")!.TextContent.ShouldBe("Row 1 (1)");
        IElement title = page.Find("thead button.col-title");
        title.TextContent.Trim().ShouldBe("Name");
        title.Click();
        page.WaitForAssertion(() => Requests[^1].SortBy.ShouldBe(nameof(Row.Name)));

        // The column beside it has none, and shows its property.
        DataRows()[0].QuerySelectorAll("td")[1].TextContent.Trim().ShouldBe("1");
    }

    [Fact]
    public void Content_in_a_column_that_links_its_row_is_drawn_inside_the_link()
    {
        RenderPage(p => p.Add(f => f.NameHref, row => row.Id == 1 ? "rows/1" : null));

        DataRows()[0]
            .QuerySelector("td > a.vibe-grid-row-link > strong")!
            .TextContent.ShouldBe("Row 1 (1)");
        DataRows()[1].QuerySelector("td > strong")!.TextContent.ShouldBe("Row 2 (2)");
    }

    // ---- A page from any sequence ----

    [Fact]
    public void A_page_made_from_a_query_runs_it_once()
    {
        int runs = 0;
        IEnumerable<int> Query()
        {
            runs++;
            yield return 1;
            yield return 2;
        }

        var made = new VibeGridPage<int>(Query(), 9);

        made.Items.Count.ShouldBe(2);
        made.Items.ShouldBe([1, 2]);
        runs.ShouldBe(1);
    }

    [Fact]
    public void A_page_made_from_a_list_known_only_as_a_sequence_does_not_copy_it()
    {
        IEnumerable<int> items = new List<int> { 1, 2 };

        new VibeGridPage<int>(items, 2).Items.ShouldBeSameAs(items);
    }

    [Fact]
    public void A_page_made_from_a_query_is_still_written_and_read_as_json()
    {
        var made = new VibeGridPage<int>(Enumerable.Range(1, 3).Where(i => i > 1), 9);

        var read = JsonSerializer.Deserialize<VibeGridPage<int>>(JsonSerializer.Serialize(made))!;

        read.Items.ShouldBe([2, 3]);
        read.TotalCount.ShouldBe(9);
    }
}

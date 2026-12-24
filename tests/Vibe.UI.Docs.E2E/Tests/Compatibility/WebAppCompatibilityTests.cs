using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;
using Vibe.UI.Docs.E2E.Infrastructure;
using Xunit;

namespace Vibe.UI.Docs.E2E.Tests.Compatibility;

[Trait("Category", TestCategories.Compatibility)]
public class WebAppCompatibilityTests : CompatibilityE2ETestBase
{
    protected override CompatibilityApp App => CompatibilityApp.WebApp;

    [Fact]
    public async Task EachScopedStylesheetIsLoadedOnce()
    {
        await NavigateToSmokePageAsync("/", "webapp-static-smoke");

        await ScopedStylesheets.ShouldEachBeLoadedOnceAsync(Page);
    }

    [Fact]
    public async Task StaticSsrRendersVibeUiComponents()
    {
        await NavigateToSmokePageAsync("/", "webapp-static-smoke");

        await Page.Locator("text=Static render path").WaitForAsync();
        await Page.Locator("text=Interactive Server").WaitForAsync();
        await Page.Locator("text=Interactive WebAssembly").WaitForAsync();
        await Page.Locator("text=Interactive Auto").WaitForAsync();

        AssertNoBrowserErrors();
    }

    [Theory]
    [InlineData("/server", "webapp-server-smoke", "server")]
    [InlineData("/client", "webapp-client-smoke", "client")]
    [InlineData("/auto", "webapp-auto-smoke", "auto")]
    public async Task InteractiveRenderModesSupportVibeUiInteractions(string path, string smokeTestId, string prefix)
    {
        await NavigateToSmokePageAsync(path, smokeTestId);
        await VerifyInteractiveSmokeAsync(prefix);

        AssertNoBrowserErrors();
    }

    // ---- The interactive boundary (charter: "One limitation to state up front") ----
    // A PropertyInput takes an expression and a Form takes child content. Neither can be
    // serialized, so neither can be handed from a static page to an interactive component.

    [Theory]
    [InlineData("server")]
    [InlineData("client")]
    [InlineData("auto")]
    public async Task AFormInsideOneInteractiveComponentWorksInEachRenderMode(string mode)
    {
        await NavigateToSmokePageAsync($"/boundary/inside/{mode}", $"boundary-{mode}");

        // The label comes from the model's metadata, on the server prerender and after hand-off.
        (await Page.Locator($"#{mode}-name-label").TextContentAsync()).ShouldNotBeNull().ShouldContain("Guest name");

        // Typed before the runtime attaches, text is lost, so type until the model answers.
        // Each attempt types something new: a browser reports a change only when the value
        // differs from the last one it reported, so the same text twice would be no retry.
        var name = Page.Locator($"#{mode}-name");
        var echo = Page.Locator($"[data-testid='boundary-{mode}-echo']");
        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        var typed = string.Empty;
        for (var attempt = 1; ; attempt++)
        {
            typed = $"Ada{attempt}";
            await name.FillAsync(typed);
            await name.BlurAsync();
            try
            {
                await Assertions.Expect(echo).ToHaveTextAsync($"{typed} for 2", new() { Timeout = 1000 });
                break;
            }
            catch (PlaywrightException) when (DateTimeOffset.UtcNow < deadline)
            {
            }
        }

        var guests = Page.Locator($"#{mode}-guests");
        await guests.FillAsync("5");
        await guests.BlurAsync();
        await Assertions.Expect(echo).ToHaveTextAsync($"{typed} for 5");

        AssertNoBrowserErrors();
    }

    [Theory]
    [InlineData("server", "ServerComponentSerializer")]
    [InlineData("client", "WebAssemblyComponentSerializer")]
    [InlineData("auto", "ServerComponentSerializer")]
    public async Task ForHandedFromAStaticPageToAnInteractivePropertyInputFailsTheRequest(string mode, string serializer)
    {
        var response = await Page.GotoAsync($"{BaseUrl.TrimEnd('/')}/boundary/field-across/{mode}");

        response.ShouldNotBeNull().Status.ShouldBe(500);
        var body = System.Net.WebUtility.HtmlDecode(await response.TextAsync());

        // The framework's message names neither PropertyInput nor For. This is the text a
        // developer sees, so the docs quote it; if it changes, the docs are wrong.
        body.ShouldContain("Serialization and deserialization of 'System.Type' instances is not supported");
        // And it is raised where the static renderer serializes an interactive component's
        // parameters, by the serializer of that render mode.
        body.ShouldContain("SSRRenderModeBoundary");
        body.ShouldContain(serializer);
    }

    [Fact]
    public async Task ChildContentHandedFromAStaticPageToAnInteractiveFormFailsTheRequest()
    {
        var response = await Page.GotoAsync($"{BaseUrl.TrimEnd('/')}/boundary/form-across");

        response.ShouldNotBeNull().Status.ShouldBe(500);
        var body = System.Net.WebUtility.HtmlDecode(await response.TextAsync());

        body.ShouldContain("Cannot pass the parameter 'ChildContent' to component 'Form`1' with rendermode 'InteractiveServerRenderMode'");
        body.ShouldContain("cannot be serialized");
    }

    [Fact]
    public async Task WithNoRenderModeAtAllTheFieldIsDrawnButNeverWritesTheModel()
    {
        await NavigateToSmokePageAsync("/boundary/none", "boundary-none");

        (await Page.Locator("#none-name-label").TextContentAsync()).ShouldNotBeNull().ShouldContain("Guest name");

        var name = Page.Locator("#none-name");
        await name.FillAsync("Ada");
        await name.BlurAsync();
        await Page.WaitForTimeoutAsync(1500);

        (await Page.Locator("[data-testid='boundary-none-echo']").TextContentAsync()).ShouldBe("[]");
        AssertNoBrowserErrors();
    }

    // ---- The grid across the same boundary ----
    // VibeGrid takes a provider, which is a delegate, and columns, which are child content.

    [Theory]
    [InlineData("server")]
    [InlineData("client")]
    [InlineData("auto")]
    public async Task AGridStartsWithThePageTheServerFetchedThenPagesAndSortsInEachRenderMode(string mode)
    {
        // What the server sends, before any script runs: the page is there, and fetching it
        // took one request.
        var prerendered = await Page.Context.APIRequest.GetAsync($"{BaseUrl.TrimEnd('/')}/grid/inside/{mode}");
        prerendered.Status.ShouldBe(200);
        var html = await prerendered.TextAsync();
        html.ShouldContain("Part 001");
        html.ShouldContain("Requests: 1");

        await NavigateToSmokePageAsync($"/grid/inside/{mode}", $"grid-{mode}");

        var grid = Page.Locator($"[data-testid='grid-{mode}']");
        var rows = grid.Locator("tbody tr[aria-rowindex]");
        var firstCell = rows.First.Locator("td").First;
        var requests = grid.Locator($"[data-testid='grid-{mode}-requests']");
        var poke = grid.Locator($"[data-testid='grid-{mode}-poke']");

        await PokeUntilInteractiveAsync(poke);

        // The interactive component is a new one, and it has asked nothing: it started with the
        // page the server fetched. The rows and the paginator are drawn from that page.
        await Assertions.Expect(requests).ToHaveTextAsync("Requests: 0");
        await Assertions.Expect(rows).ToHaveCountAsync(10);
        await Assertions.Expect(firstCell).ToHaveTextAsync("Part 001");
        await Assertions.Expect(grid.Locator(".vibe-grid-pager").GetByText("10", new() { Exact = true })).ToBeVisibleAsync();

        await grid.Locator(".vibe-grid-pager").GetByText("2", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(firstCell).ToHaveTextAsync("Part 011");
        await Assertions.Expect(requests).ToHaveTextAsync("Requests: 1");

        await grid.Locator("thead button.col-title", new() { HasTextString = "Stock" }).ClickAsync();
        await Assertions.Expect(requests).ToHaveTextAsync("Requests: 2");
        await Assertions
            .Expect(grid.Locator("thead th", new() { HasTextString = "Stock" }))
            .ToHaveAttributeAsync("aria-sort", "ascending");

        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task AProviderHandedFromAStaticPageToAnInteractiveGridFailsTheRequest()
    {
        var response = await Page.GotoAsync($"{BaseUrl.TrimEnd('/')}/grid/provider-across");

        response.ShouldNotBeNull().Status.ShouldBe(500);
        var body = System.Net.WebUtility.HtmlDecode(await response.TextAsync());

        // A delegate is refused by name, unlike the expression a PropertyInput takes.
        body.ShouldContain("Cannot pass the parameter 'ItemsProvider' to component 'VibeGrid`1' with rendermode 'InteractiveServerRenderMode'");
        body.ShouldContain("cannot be serialized");
    }

    [Theory]
    [InlineData("keyed", "Alpha: 0, Beta: 0")]
    [InlineData("unkeyed", "Alpha: 1, Beta: 1")]
    public async Task TwoGridsInOneComponentStartWithTheirOwnPagesOnlyWhenEachHasAKey(string route, string interactiveRequests)
    {
        await NavigateToSmokePageAsync($"/grid/two/{route}", "two-grids");

        var poke = Page.GetByTestId("two-grids-poke");
        await PokeUntilInteractiveAsync(poke);

        // Keyed: neither asks. Unkeyed: the two share a name, so nothing is kept for either and
        // each asks once. Either way each grid shows its own rows.
        await Assertions.Expect(Page.GetByTestId("two-grids-requests")).ToHaveTextAsync(interactiveRequests);
        await Assertions
            .Expect(Page.Locator("[data-testid='first'] tbody tr[aria-rowindex] td").First)
            .ToHaveTextAsync("Alpha 1");
        await Assertions
            .Expect(Page.Locator("[data-testid='second'] tbody tr[aria-rowindex] td").First)
            .ToHaveTextAsync("Beta 1");

        AssertNoBrowserErrors();
    }

    [Theory]
    [InlineData("keyed", "Requests: 0")]
    [InlineData("unkeyed", "Requests: 1")]
    public async Task TheSameGridComponentTwiceOnAPageShowsItsOwnRowsAndKeepsItsPageOnlyWithAKey(string route, string interactiveRequests)
    {
        await NavigateToSmokePageAsync($"/grid/twice/{route}", "grid-left");

        foreach (var (mode, label) in new[] { ("left", "Left"), ("right", "Right") })
        {
            var grid = Page.Locator($"[data-testid='grid-{mode}']");
            await PokeUntilInteractiveAsync(grid.Locator($"[data-testid='grid-{mode}-poke']"));

            await Assertions.Expect(grid.Locator($"[data-testid='grid-{mode}-requests']")).ToHaveTextAsync(interactiveRequests);
            await Assertions.Expect(grid.Locator("tbody tr[aria-rowindex]")).ToHaveCountAsync(10);
            await Assertions.Expect(grid.Locator("tbody tr[aria-rowindex] td").First).ToHaveTextAsync($"{label} 001");
        }

        // A grid under its own name keeps its page whatever the other two do with theirs.
        var third = Page.Locator("[data-testid='grid-third']");
        await PokeUntilInteractiveAsync(third.Locator("[data-testid='grid-third-poke']"));
        await Assertions.Expect(third.Locator("[data-testid='grid-third-requests']")).ToHaveTextAsync("Requests: 0");
        await Assertions.Expect(third.Locator("tbody tr[aria-rowindex] td").First).ToHaveTextAsync("Third 001");

        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task AGridOnAPageWithNoRenderModeIsRenderedAndAnInteractiveGridBesideItStillStartsWithItsPage()
    {
        // With the attribute the framework offers for this, a grid on a static page failed the
        // request: a component with no render mode cannot keep state. Seen as an HTTP 500.
        var response = await Page.Context.APIRequest.GetAsync($"{BaseUrl.TrimEnd('/')}/grid/static");
        response.Status.ShouldBe(200);
        var html = await response.TextAsync();
        html.ShouldContain("Static 001");
        html.ShouldContain("Beside 001");

        await NavigateToSmokePageAsync("/grid/static", "grid-static");

        var still = Page.Locator("[data-testid='grid-static']");
        await Assertions.Expect(still.Locator("tbody tr[aria-rowindex]")).ToHaveCountAsync(10);
        await Assertions.Expect(still.Locator("[data-testid='grid-static-requests']")).ToHaveTextAsync("Requests: 1");

        var beside = Page.Locator("[data-testid='grid-beside']");
        await PokeUntilInteractiveAsync(beside.Locator("[data-testid='grid-beside-poke']"));
        await Assertions.Expect(beside.Locator("[data-testid='grid-beside-requests']")).ToHaveTextAsync("Requests: 0");
        await Assertions.Expect(beside.Locator("tbody tr[aria-rowindex] td").First).ToHaveTextAsync("Beside 001");

        AssertNoBrowserErrors();
    }

    // ---- Dialogs and toasts belong to the user who asked ----

    [Fact]
    public async Task ADialogAndAToastOpenedByOneUserOfAServerAppAreNotShownToAnother()
    {
        // Two browser contexts are two users: separate cookies, separate circuits, one server.
        var url = $"{BaseUrl.TrimEnd('/')}/services/per-user";
        await using var otherContext = await Page.Context.Browser!.NewContextAsync();
        var other = await otherContext.NewPageAsync();

        await Page.GotoAsync($"{url}?who=Ada");
        await other.GotoAsync($"{url}?who=Grace");
        await PokeUntilInteractiveAsync(Page.GetByTestId("services-poke"));
        await PokeUntilInteractiveAsync(other.GetByTestId("services-poke"));

        await Page.GetByTestId("services-toast").ClickAsync();
        await Assertions.Expect(Page.GetByText("A toast for Ada")).ToBeVisibleAsync();

        await Page.GetByTestId("services-dialog").ClickAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Dialog)).ToContainTextAsync("Only Ada asked for this.");

        // Time for anything handed to Grace's circuit to reach her page. Then she does
        // something, so her page has rendered since, and it is looked at again.
        await other.WaitForTimeoutAsync(500);
        await Assertions.Expect(other.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
        await Assertions.Expect(other.GetByText("A toast for Ada")).ToHaveCountAsync(0);
        await other.GetByTestId("services-poke").ClickAsync();
        await Assertions.Expect(other.GetByTestId("services-poke")).Not.ToHaveTextAsync("Poked 1");
        await Assertions.Expect(other.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
        await Assertions.Expect(other.GetByText("A toast for Ada")).ToHaveCountAsync(0);

        // And Grace can open her own while Ada's is still up.
        await other.GetByTestId("services-dialog").ClickAsync();
        await Assertions.Expect(other.GetByRole(AriaRole.Dialog)).ToContainTextAsync("Only Grace asked for this.");
        await Assertions.Expect(Page.GetByRole(AriaRole.Dialog)).ToContainTextAsync("Only Ada asked for this.");
        await Assertions.Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task ADialogOpenedStraightAfterAnotherIsShownTrappedAndFocusedLikeTheFirst()
    {
        await Page.GotoAsync($"{BaseUrl.TrimEnd('/')}/services/per-user?who=Ada");
        await PokeUntilInteractiveAsync(Page.GetByTestId("services-poke"));

        await Page.GetByTestId("services-chain").ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await Assertions.Expect(dialog).ToContainTextAsync("You can change the name.");
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Rename" }).ClickAsync();

        // The second dialog opens from the code that was waiting on the first.
        await Assertions.Expect(dialog).ToContainTextAsync("What should it be called?");
        await Assertions.Expect(dialog).ToHaveCountAsync(1);
        var box = dialog.GetByRole(AriaRole.Textbox);
        await Assertions.Expect(box).ToBeFocusedAsync();

        // Focus is held inside it: from the last control, Tab comes round to the first.
        for (var press = 0; press < 6; press++)
        {
            await Page.Keyboard.PressAsync("Tab");
            (
                await Page.EvaluateAsync<bool>(
                    "() => document.querySelector('[role=dialog]').contains(document.activeElement)")
            ).ShouldBeTrue($"focus left the dialog on Tab {press + 1}");
        }

        await box.FillAsync("Gasket");
        await dialog.GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
        await Assertions.Expect(Page.GetByTestId("services-chain-result")).ToHaveTextAsync("Renamed to \"Gasket\".");
        await Assertions.Expect(dialog).ToHaveCountAsync(0);

        // And the page behind is usable again: the trap was let go.
        await Page.GetByTestId("services-poke").ClickAsync();
        AssertNoBrowserErrors();
    }

    [Fact]
    public async Task ADialogAskedForWhereTheOnlyContainerIsOutsideTheInteractiveComponentSaysWhatIsWrong()
    {
        await Page.GotoAsync($"{BaseUrl.TrimEnd('/')}/services/container-outside");
        await PokeUntilInteractiveAsync(Page.GetByTestId("services-poke"));

        await Page.GetByTestId("services-dialog").ClickAsync();

        // No dialog can show: the container on the page is not this user's. The caller is
        // told so at once, and told where a container has to be, and is not left waiting.
        var said = Page.GetByTestId("services-chain-result");
        await Assertions.Expect(said).ToContainTextAsync("Could not show:");
        await Assertions.Expect(said).ToContainTextAsync("interactive");
        await Assertions.Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
    }

    // ---- Links that know the current address (B4.1) ----

    private ILocator NavLinkOf(string mode, string which) => Page.GetByTestId($"nav-{mode}-{which}");

    // Which of a set's links say they are the page being shown.
    private async Task ExpectCurrentAsync(string mode, bool one, bool two, bool underOne)
    {
        foreach (var (which, current) in new[] { ("one", one), ("two", two), ("under-one", underOne) })
        {
            var link = NavLinkOf(mode, which);
            if (current)
            {
                await Assertions.Expect(link).ToHaveAttributeAsync("aria-current", "page");
                await Assertions.Expect(link).ToContainClassAsync("vibe-link-current");
            }
            else
            {
                await Assertions.Expect(link).Not.ToHaveAttributeAsync("aria-current", new Regex(".*"));
                await Assertions.Expect(link).Not.ToContainClassAsync("vibe-link-current");
            }
        }

        // A link not asked to match never marks itself, whatever the address.
        await Assertions.Expect(NavLinkOf(mode, "plain")).Not.ToHaveAttributeAsync("aria-current", new Regex(".*"));
    }

    [Fact]
    public async Task ALinkMarksTheCurrentAddressOnAStaticPageAndInInteractiveComponentsThatOutliveTheNavigation()
    {
        await NavigateToSmokePageAsync("/nav/one", "nav-pages");
        await PokeUntilInteractiveAsync(Page.GetByTestId("nav-server-poke"));
        await PokeUntilInteractiveAsync(Page.GetByTestId("nav-client-poke"));

        string[] modes = ["static", "server", "client"];
        foreach (var mode in modes)
        {
            await ExpectCurrentAsync(mode, one: true, two: false, underOne: true);
        }

        // Set on the document that is showing. Still there afterwards: the navigation was done
        // in place and the page was not loaded again.
        await Page.EvaluateAsync("() => { window.__sameDocument = true; }");
        var serverInstance = await Page.GetByTestId("nav-server-instance").TextContentAsync();
        var clientInstance = await Page.GetByTestId("nav-client-instance").TextContentAsync();

        await NavLinkOf("static", "two").ClickAsync();
        await Page.WaitForURLAsync($"{BaseUrl.TrimEnd('/')}/nav/two");
        foreach (var mode in modes)
        {
            await ExpectCurrentAsync(mode, one: false, two: true, underOne: false);
        }

        (await Page.EvaluateAsync<bool>("() => window.__sameDocument === true")).ShouldBeTrue(
            "the page was loaded again, so this did not test a navigation done in place");

        // The interactive ones are the same components as before, with what they had counted.
        // Nothing rendered them again for the new address: they heard of it.
        await Assertions.Expect(Page.GetByTestId("nav-server-instance")).ToHaveTextAsync(serverInstance!);
        await Assertions.Expect(Page.GetByTestId("nav-client-instance")).ToHaveTextAsync(clientInstance!);
        await Assertions.Expect(Page.GetByTestId("nav-server-poke")).Not.ToHaveTextAsync("Poked 0");

        // Under an address: the link that takes everything under it is current, the exact one
        // is not. Clicked in an interactive set this time.
        await NavLinkOf("client", "plain").ClickAsync();
        await Page.WaitForURLAsync($"{BaseUrl.TrimEnd('/')}/nav/one/detail");
        foreach (var mode in modes)
        {
            await ExpectCurrentAsync(mode, one: false, two: false, underOne: true);
        }

        // And back, with the browser's own button.
        await Page.GoBackAsync();
        await Page.WaitForURLAsync($"{BaseUrl.TrimEnd('/')}/nav/two");
        foreach (var mode in modes)
        {
            await ExpectCurrentAsync(mode, one: false, two: true, underOne: false);
        }

        // The three addresses are gone to in place, and a fetch for one of them that the
        // framework dropped and asked for again is not an error. Seen once in CI: "/nav/two -
        // net::ERR_ABORTED", with every mark above already right.
        AssertNoBrowserErrors("/nav/one", "/nav/two", "/nav/one/detail");
    }

    // ---- Rows that are links (B3.4) ----

    private ILocator RowOf(int id) =>
        Page.Locator("[data-testid='grid-rows'] tbody tr[aria-rowindex]").Nth(id - 1);

    private string RowsUrl(string rest = "") => $"{BaseUrl.TrimEnd('/')}/grid/rows{rest}";

    // A click where a person would click: at a point, on whatever is there. Asked to click the
    // cell itself, Playwright refuses, because the row's link is over it and would get the
    // click. That is the feature.
    private async Task ClickTheMiddleOfAsync(ILocator cell, MouseButton button = MouseButton.Left)
    {
        // The click goes to viewport coordinates, so the cell has to be on screen when they are
        // read, and still under them when the button goes down. Both are checked here because a
        // click that misses says nothing: the test only times out waiting for a page that never
        // comes.
        await cell.ScrollIntoViewIfNeededAsync();
        var box = (await cell.BoundingBoxAsync()).ShouldNotBeNull();
        double x = box.X + (box.Width / 2);
        double y = box.Y + (box.Height / 2);

        var under = await cell.EvaluateAsync<string>(
            @"(cell, point) => {
                const hit = document.elementFromPoint(point[0], point[1]);
                if (!hit) return `nothing (viewport ${innerWidth}x${innerHeight}, scrolled ${scrollY})`;
                const row = cell.closest('tr');
                return row.contains(hit) ? 'row' : `${hit.tagName.toLowerCase()}.${hit.className} outside the row`;
            }",
            new[] { x, y });
        under.ShouldBe("row", $"what is under the click point ({x:0}, {y:0})");

        await Page.Mouse.ClickAsync((float)x, (float)y, new() { Button = button });
    }

    private ILocator StockCellOf(int id) => RowOf(id).Locator("td").Nth(2);

    private bool IsWebKit => Page.Context.Browser!.BrowserType.Name == "webkit";

    [Fact]
    public async Task ARowLinkCoversItsOwnRowAndNoOther()
    {
        await NavigateToSmokePageAsync("/grid/rows", "grid-rows");

        // The link's hit area, measured: as wide and as tall as its row. Laid out against the
        // table instead, every row's link would cover every row, and a click would follow the
        // last one whichever row it landed on.
        for (var id = 1; id <= 10; id += 4)
        {
            var sizes = await RowOf(id).EvaluateAsync<double[]>(
                @"row => {
                    const link = row.querySelector('a.vibe-grid-row-link');
                    const area = getComputedStyle(link, '::after');
                    const box = row.getBoundingClientRect();
                    return [parseFloat(area.width), parseFloat(area.height), box.width, box.height];
                }");
            sizes[0].ShouldBe(sizes[2], 1.5, $"row {id}: the link's width against the row's");
            sizes[1].ShouldBe(sizes[3], 1.5, $"row {id}: the link's height against the row's");
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(10)]
    public async Task AClickAnywhereOnARowFollowsThatRowsLink(int id)
    {
        await NavigateToSmokePageAsync("/grid/rows", "grid-rows");

        // On the stock cell, which holds no link of its own.
        await ClickTheMiddleOfAsync(StockCellOf(id));

        try
        {
            await Page.WaitForURLAsync(RowsUrl($"/{id}"));
        }
        catch (TimeoutException timeout)
        {
            // Seen once in CI with nothing to go on. Where the page is says whether the click
            // went nowhere or the row's page started and never finished loading.
            throw new TimeoutException($"After the click on row {id} the page is at {Page.Url}.", timeout);
        }

        await Assertions.Expect(Page.GetByTestId("row-detail")).ToHaveTextAsync($"Row {id}");
    }

    [Fact]
    public async Task ARowLinkIsReachedAndFollowedFromTheKeyboardAndShowsItsFocusOnTheRow()
    {
        await NavigateToSmokePageAsync("/grid/rows", "grid-rows");

        // Three Tabs from the top of the page: the box that holds the table, which takes focus
        // so that a keyboard can scroll it on a narrow screen, then the first row's button,
        // then its link. Not in WebKit: Safari leaves links out of the Tab
        // order unless the user has asked for them, and neither Tab nor Option+Tab reached one
        // in Playwright's build. There the link is given focus by script, which shows that it
        // takes focus and what it looks like focused, and not that Tab gets to it.
        var first = RowOf(1).Locator("a.vibe-grid-row-link");
        if (IsWebKit)
        {
            await Page.Keyboard.PressAsync("Tab");
            await first.FocusAsync();
        }
        else
        {
            await Page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(Page.Locator(".vibe-grid-scroll")).ToBeFocusedAsync();
            await Page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(Page.GetByTestId("before-1")).ToBeFocusedAsync();
            await Page.Keyboard.PressAsync("Tab");
        }

        await Assertions.Expect(first).ToBeFocusedAsync();

        var ring = await first.EvaluateAsync<string[]>(
            @"link => {
                const area = getComputedStyle(link, '::after');
                return [getComputedStyle(link).outlineStyle, area.outlineStyle, area.outlineWidth];
            }");
        ring[0].ShouldBe("none");
        ring[1].ShouldBe("solid");
        ring[2].ShouldBe("2px");

        await Page.Keyboard.PressAsync("Enter");

        await Page.WaitForURLAsync(RowsUrl("/1"));
    }

    [Fact]
    public async Task AnotherLinkAndAButtonInARowAnswerForThemselves()
    {
        await NavigateToSmokePageAsync("/grid/rows", "grid-rows");

        // By position, as a person clicks: asked for the button itself, Playwright would wait
        // for whatever covered it to move away, and never report that the click went elsewhere.
        await ClickTheMiddleOfAsync(Page.GetByTestId("before-4"));
        await ClickTheMiddleOfAsync(Page.GetByTestId("button-4"));
        await Page.WaitForTimeoutAsync(300);
        Page.Url.ShouldBe(RowsUrl());

        await ClickTheMiddleOfAsync(Page.GetByTestId("other-4"));
        await Page.WaitForURLAsync(RowsUrl("/other/4"));
        await Assertions.Expect(Page.GetByTestId("row-other")).ToHaveTextAsync("History of row 4");
    }

    [Fact]
    public async Task ARowWithNowhereToGoIsPlainTextAndAClickOnItDoesNothing()
    {
        await NavigateToSmokePageAsync("/grid/rows", "grid-rows");

        await Assertions.Expect(RowOf(7).Locator("a.vibe-grid-row-link")).ToHaveCountAsync(0);
        await Assertions.Expect(RowOf(7).Locator("td").Nth(1)).ToHaveTextAsync("Row 07");

        await ClickTheMiddleOfAsync(StockCellOf(7));
        Page.Url.ShouldBe(RowsUrl());
    }

    [Fact]
    public async Task AModifierClickOnARowOpensItsPageInANewTabAndLeavesThisOne()
    {
        await NavigateToSmokePageAsync("/grid/rows", "grid-rows");

        var opened = await Page.Context.RunAndWaitForPageAsync(async () =>
        {
            await Page.Keyboard.DownAsync("ControlOrMeta");
            await ClickTheMiddleOfAsync(StockCellOf(3));
            await Page.Keyboard.UpAsync("ControlOrMeta");
        });
        await opened.WaitForURLAsync(RowsUrl("/3"));

        Page.Url.ShouldBe(RowsUrl());
        await opened.CloseAsync();
    }

    [Fact]
    public async Task AMiddleClickOnARowOpensItsPageInANewTabAndLeavesThisOne()
    {
        await NavigateToSmokePageAsync("/grid/rows", "grid-rows");

        if (IsWebKit)
        {
            // Playwright's WebKit opens no tab for a middle click on any link, so there is
            // nothing to measure there. What makes a middle click work is that the row's hit
            // area is a real link with an address, and that much is checked.
            (await RowOf(6).Locator("a.vibe-grid-row-link").GetAttributeAsync("href")).ShouldBe("/grid/rows/6");
            return;
        }

        var opened = await Page.Context.RunAndWaitForPageAsync(
            () => ClickTheMiddleOfAsync(StockCellOf(6), MouseButton.Middle),
            new() { Timeout = 8000 });
        await opened.WaitForURLAsync(RowsUrl("/6"));

        Page.Url.ShouldBe(RowsUrl());
        await opened.CloseAsync();
    }

    // Interactive once a click is counted. Each attempt is a new click, so it can be repeated.
    private static async Task PokeUntilInteractiveAsync(ILocator poke)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        while (true)
        {
            await poke.ClickAsync();
            try
            {
                await Assertions.Expect(poke).Not.ToHaveTextAsync("Poked 0", new() { Timeout = 1000 });
                break;
            }
            catch (PlaywrightException) when (DateTimeOffset.UtcNow < deadline)
            {
            }
        }
    }
}

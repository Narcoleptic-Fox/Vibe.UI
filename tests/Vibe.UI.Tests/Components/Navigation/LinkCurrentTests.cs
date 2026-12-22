using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Vibe.UI.Tests.Components.Navigation;

/// <summary>
/// B4.1: a <c>Link</c> given a <c>Match</c> marks itself when its address is the page being
/// shown. The matching is Blazor's, so the rules are not restated here: each case is put to a
/// <c>NavLink</c> as well, and the two have to agree.
/// </summary>
public class LinkCurrentTests : TestBase
{
    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<Link> RenderLink(string href, NavLinkMatch? match) =>
        Render<Link>(parameters =>
            parameters.Add(p => p.Href, href).Add(p => p.Match, match).AddChildContent("Items")
        );

    private static bool IsCurrent(IRenderedComponent<Link> link) =>
        link.Find("a").GetAttribute("aria-current") == "page";

    [Theory]
    // The address itself.
    [InlineData("items", "items", NavLinkMatch.All)]
    [InlineData("items", "items", NavLinkMatch.Prefix)]
    // A page under it.
    [InlineData("items/3", "items", NavLinkMatch.All)]
    [InlineData("items/3", "items", NavLinkMatch.Prefix)]
    // Another address that only starts with the same letters.
    [InlineData("items-archive", "items", NavLinkMatch.Prefix)]
    [InlineData("itemsets/1", "items", NavLinkMatch.Prefix)]
    // Somewhere else.
    [InlineData("users", "items", NavLinkMatch.All)]
    [InlineData("users", "items", NavLinkMatch.Prefix)]
    // A query string and a fragment on the page being shown.
    [InlineData("items?page=2", "items", NavLinkMatch.All)]
    [InlineData("items#top", "items", NavLinkMatch.All)]
    [InlineData("items?page=2", "items", NavLinkMatch.Prefix)]
    // A trailing slash on either side, and capitals.
    [InlineData("items/", "items", NavLinkMatch.All)]
    [InlineData("items", "items/", NavLinkMatch.All)]
    [InlineData("Items", "items", NavLinkMatch.All)]
    // The home page, written "./" (an empty Href makes the link a button). Under Prefix every
    // page is under it.
    [InlineData("", "./", NavLinkMatch.All)]
    [InlineData("items", "./", NavLinkMatch.All)]
    [InlineData("items", "./", NavLinkMatch.Prefix)]
    // An address written from the root.
    [InlineData("items/3", "/items", NavLinkMatch.Prefix)]
    public void A_link_is_current_exactly_when_Blazors_NavLink_is_active(
        string shown,
        string href,
        NavLinkMatch match
    )
    {
        Navigation.NavigateTo(shown);

        var navLink = Render<NavLink>(parameters =>
            parameters.AddUnmatched("href", href).Add(p => p.Match, match)
        );
        bool expected = navLink.Find("a").ClassList.Contains("active");

        var link = RenderLink(href, match);

        IsCurrent(link).ShouldBe(expected);
        link.Find("a").ClassList.Contains("vibe-link-current").ShouldBe(expected);
    }

    [Fact]
    public void The_cases_above_hold_both_answers()
    {
        // A table that only ever said "not current" would agree with a link that never marks
        // itself. Three that must be current and three that must not, stated outright.
        Navigation.NavigateTo("items/3");

        IsCurrent(RenderLink("items", NavLinkMatch.Prefix)).ShouldBeTrue();
        IsCurrent(RenderLink("items/3", NavLinkMatch.All)).ShouldBeTrue();
        IsCurrent(RenderLink("./", NavLinkMatch.Prefix)).ShouldBeTrue();

        IsCurrent(RenderLink("items", NavLinkMatch.All)).ShouldBeFalse();
        IsCurrent(RenderLink("users", NavLinkMatch.Prefix)).ShouldBeFalse();
        IsCurrent(RenderLink("item", NavLinkMatch.Prefix)).ShouldBeFalse();
    }

    [Theory]
    // What the docs page says of Blazor's matching, stated outright. If the framework changes
    // one of these, this goes red and the page is to be corrected, not this table.
    [InlineData("items?page=2", "items", NavLinkMatch.All, true)]
    [InlineData("items#top", "items", NavLinkMatch.All, true)]
    [InlineData("Items", "items", NavLinkMatch.All, true)]
    // A slash at the end of the link's own address is forgiven. One at the end of the address
    // being shown is not: under All that is another page. The docs page claims neither.
    [InlineData("items", "items/", NavLinkMatch.All, true)]
    [InlineData("items/", "items", NavLinkMatch.All, false)]
    [InlineData("items/", "items", NavLinkMatch.Prefix, true)]
    [InlineData("items-archive", "items", NavLinkMatch.Prefix, false)]
    [InlineData("items/3", "items", NavLinkMatch.All, false)]
    public void What_the_docs_page_says_of_the_matching_is_so(
        string shown, string href, NavLinkMatch match, bool current)
    {
        Navigation.NavigateTo(shown);

        IsCurrent(RenderLink(href, match)).ShouldBe(current);
    }

    [Fact]
    public void The_mark_follows_navigation_without_the_link_being_rendered_again()
    {
        Navigation.NavigateTo("users");
        var link = RenderLink("items", NavLinkMatch.Prefix);
        IsCurrent(link).ShouldBeFalse();

        Navigation.NavigateTo("items");
        link.WaitForAssertion(() => IsCurrent(link).ShouldBeTrue());

        Navigation.NavigateTo("items/3");
        link.WaitForAssertion(() => IsCurrent(link).ShouldBeTrue());

        Navigation.NavigateTo("users");
        link.WaitForAssertion(() => IsCurrent(link).ShouldBeFalse());
        link.Find("a").ClassList.ShouldNotContain("vibe-link-current");
    }

    [Fact]
    public void A_link_first_rendered_on_its_own_page_is_current_at_once()
    {
        // A page with no render mode renders once and hears of no navigation. What it shows
        // has to be right in that one render.
        Navigation.NavigateTo("items");

        var link = RenderLink("items", NavLinkMatch.All);

        link.RenderCount.ShouldBe(1);
        IsCurrent(link).ShouldBeTrue();
    }

    [Fact]
    public void Without_a_match_the_link_takes_no_notice_of_the_address()
    {
        Navigation.NavigateTo("items");
        var link = RenderLink("items", match: null);

        IsCurrent(link).ShouldBeFalse();
        link.Find("a").HasAttribute("aria-current").ShouldBeFalse();

        Navigation.NavigateTo("users");
        Navigation.NavigateTo("items");

        link.RenderCount.ShouldBe(1);
        IsCurrent(link).ShouldBeFalse();
    }

    [Fact]
    public void A_link_to_another_site_a_disabled_link_and_a_button_are_never_current()
    {
        Navigation.NavigateTo("items");

        var external = RenderLink("https://example.com/items", NavLinkMatch.Prefix);
        external.Find("a").HasAttribute("aria-current").ShouldBeFalse();

        var disabled = Render<Link>(parameters =>
            parameters
                .Add(p => p.Href, "items")
                .Add(p => p.Match, NavLinkMatch.All)
                .Add(p => p.Disabled, true)
                .AddChildContent("Items")
        );
        disabled.Find("span").HasAttribute("aria-current").ShouldBeFalse();

        var button = Render<Link>(parameters =>
            parameters.Add(p => p.Match, NavLinkMatch.All).AddChildContent("Items")
        );
        button.Find("button").HasAttribute("aria-current").ShouldBeFalse();
    }

    [Fact]
    public void A_current_link_keeps_its_classes_its_extra_attributes_and_its_click()
    {
        Navigation.NavigateTo("items");
        int clicks = 0;

        var link = Render<Link>(parameters =>
            parameters
                .Add(p => p.Href, "items")
                .Add(p => p.Match, NavLinkMatch.All)
                .Add(p => p.Variant, Link.LinkVariant.Muted)
                .Add(p => p.Class, "mine")
                .AddUnmatched("data-testid", "nav-items")
                .Add(p => p.OnClick, _ => clicks++)
                .AddChildContent("Items")
        );

        var anchor = link.Find("a");
        anchor.GetAttribute("href").ShouldBe("items");
        anchor.GetAttribute("data-testid").ShouldBe("nav-items");
        anchor.ClassList.ShouldContain("vibe-link");
        anchor.ClassList.ShouldContain("vibe-link-muted");
        anchor.ClassList.ShouldContain("mine");
        anchor.ClassList.ShouldContain("vibe-link-current");
        anchor.TextContent.Trim().ShouldBe("Items");

        anchor.Click();
        clicks.ShouldBe(1);
    }

    [Fact]
    public void Exactly_one_anchor_is_drawn_and_it_is_the_links_own()
    {
        // NavLink is used for its judgement and not its drawing: an anchor it wrote would not
        // carry this component's styles.
        Navigation.NavigateTo("items");

        var link = RenderLink("items", NavLinkMatch.All);

        link.FindAll("a").Count.ShouldBe(1);
        link.Find("a").ClassList.ShouldNotContain("active");
    }
}

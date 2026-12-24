using AngleSharp.Dom;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Vibe.UI.Components;

namespace Vibe.UI.Tests.Components.DataGrid;

/// <summary>
/// What the grid shows while there are no rows: a skeleton until the first answer, a message when
/// the answer is empty, and a message with a way to try again when the provider throws.
/// </summary>
public class VibeGridStatesTests : GridTestBase
{
    private IRenderedComponent<VibeGridStatesFixture> page = default!;

    private List<VibeGridStatesFixture.Asked> Questions => page.Instance.Questions;

    private void RenderPage(bool customContent = false)
    {
        page = Render<VibeGridStatesFixture>(p => p.Add(f => f.CustomContent, customContent));
        page.WaitForAssertion(() => Questions.Count.ShouldBe(1));
    }

    private Task Answer(int question, int count, int total) =>
        page.InvokeAsync(() =>
            Questions[question].Answer.SetResult(VibeGridStatesFixture.Page(count, total))
        );

    private Task Fail(int question, Exception? error = null) =>
        page.InvokeAsync(() =>
            Questions[question].Answer.SetException(error ?? new HttpRequestException("No server"))
        );

    // Not awaited by the tests: it finishes when its answer comes, which they give later.
    private Task Refresh() => page.InvokeAsync(() => page.Instance.Grid.RefreshAsync());

    private int DataRows => page.FindAll("tbody tr[aria-rowindex]").Count;

    private IElement Status => page.Find(".vibe-grid > [role=status]");

    private IElement Table => page.Find("table.quickgrid");

    private bool Busy => page.Find(".vibe-grid-scroll").GetAttribute("aria-busy") == "true";

    private void ShouldShowASkeleton()
    {
        Table.ClassList.ShouldContain("vibe-grid-skeleton");
        Status.TextContent.Trim().ShouldBe("Loading");
        Busy.ShouldBeTrue();
        page.FindAll(".vibe-grid-message").ShouldBeEmpty();
    }

    private void ShouldShowTheFailure()
    {
        page.Find(".vibe-grid > [role=alert]").TextContent.ShouldContain("The rows could not be loaded.");
        Table.ClassList.ShouldContain("vibe-grid-no-rows");
        DataRows.ShouldBe(0);
        Busy.ShouldBeFalse();
    }

    // ---- Loading ----

    [Fact]
    public async Task Until_the_first_answer_the_table_is_a_skeleton_and_says_that_it_loads()
    {
        RenderPage();

        page.WaitForAssertion(ShouldShowASkeleton);
        // One blank row for each row the page will hold, so nothing moves when they arrive.
        page.FindAll("tbody tr").Count.ShouldBe(10);

        await Answer(0, count: 10, total: 95);

        page.WaitForAssertion(() => DataRows.ShouldBe(10));
        Table.ClassList.ShouldNotContain("vibe-grid-skeleton");
        Status.TextContent.Trim().ShouldBeEmpty();
        Busy.ShouldBeFalse();
    }

    [Fact]
    public async Task Rows_already_there_stay_while_newer_ones_load()
    {
        RenderPage();
        await Answer(0, count: 10, total: 10);
        Task refresh = Refresh();

        page.WaitForAssertion(() => Busy.ShouldBeTrue());
        DataRows.ShouldBe(10);
        Table.ClassList.ShouldContain("loading");
        Table.ClassList.ShouldNotContain("vibe-grid-skeleton");
        Status.TextContent.Trim().ShouldBeEmpty();

        await Answer(1, count: 4, total: 4);
        await refresh;
        page.WaitForAssertion(() => DataRows.ShouldBe(4));
        Busy.ShouldBeFalse();
    }

    // ---- Empty ----

    [Fact]
    public async Task An_answer_with_no_rows_says_so_and_leaves_no_blank_rows()
    {
        RenderPage();
        await Answer(0, count: 0, total: 0);

        page.WaitForAssertion(() => Status.TextContent.Trim().ShouldBe("No results."));
        // The stylesheet takes QuickGrid's blank rows away by this class.
        Table.ClassList.ShouldContain("vibe-grid-no-rows");
        page.FindAll("[role=alert]").ShouldBeEmpty();
        page.FindAll(".vibe-grid-pager").ShouldBeEmpty();
    }

    [Fact]
    public async Task The_empty_message_stays_while_the_next_answer_is_awaited()
    {
        RenderPage();
        await Answer(0, count: 0, total: 0);
        Task refresh = Refresh();

        // As with a filter typed letter by letter: a skeleton here would flash at every letter.
        page.WaitForAssertion(() => Busy.ShouldBeTrue());
        Status.TextContent.Trim().ShouldBe("No results.");
        page.Find(".vibe-grid-message").ClassList.ShouldContain("vibe-grid-message-stale");
        Table.ClassList.ShouldNotContain("vibe-grid-skeleton");

        await Answer(1, count: 3, total: 3);
        await refresh;
        page.WaitForAssertion(() => DataRows.ShouldBe(3));
        page.FindAll(".vibe-grid-message").ShouldBeEmpty();
        Table.ClassList.ShouldNotContain("vibe-grid-no-rows");
    }

    [Fact]
    public async Task A_page_can_say_in_its_own_words_that_there_is_nothing()
    {
        RenderPage(customContent: true);
        await Answer(0, count: 0, total: 0);

        page.WaitForAssertion(() => page.Find(".vibe-grid-message #add").ShouldNotBeNull());
        Status.TextContent.ShouldNotContain("No results.");
    }

    [Fact]
    public async Task A_list_that_got_shorter_than_the_page_shown_goes_back_and_is_not_called_empty()
    {
        RenderPage();
        await Answer(0, count: 10, total: 11);
        page.WaitForAssertion(() => page.FindAll(".vibe-grid-pager").Count.ShouldBe(1));
        _ = page.InvokeAsync(() =>
            page.FindAll(".vibe-grid-pager a, .vibe-grid-pager button")
                .First(e => e.TextContent.Trim() == "2")
                .Click()
        );
        page.WaitForAssertion(() => Questions.Count.ShouldBe(2));

        // The one row of page 2 is deleted before it is fetched.
        await Answer(1, count: 0, total: 10);

        page.WaitForAssertion(() => Questions.Count.ShouldBe(3));
        Questions[2].Request.Page.ShouldBe(0);
        Status.TextContent.Trim().ShouldBeEmpty();
        await Answer(2, count: 10, total: 10);
        page.WaitForAssertion(() => DataRows.ShouldBe(10));
    }

    // ---- Failed ----

    [Fact]
    public async Task A_provider_that_throws_is_reported_in_the_grid_and_not_asked_again_by_a_render()
    {
        RenderPage();
        await Fail(0);
        page.WaitForAssertion(ShouldShowTheFailure);

        page.Find("#poke").Click();
        page.Find("#poke").Click();

        ShouldShowTheFailure();
        Questions.Count.ShouldBe(1);
        // What the exception says is for a developer.
        page.Markup.ShouldNotContain("No server");
    }

    [Fact]
    public void A_provider_that_throws_before_it_returns_a_task_is_reported_too()
    {
        page = Render<VibeGridStatesFixture>(p =>
            p.Add(f => f.AnswerAtOnce, _ => throw new InvalidOperationException("At once")));

        page.WaitForAssertion(ShouldShowTheFailure);
        Questions.Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_timeout_is_a_failure_though_it_is_reported_as_a_cancellation()
    {
        RenderPage();

        // As HttpClient does it. Nobody withdrew the question.
        await Fail(0, new TaskCanceledException("Timed out"));

        page.WaitForAssertion(ShouldShowTheFailure);
    }

    [Theory]
    [InlineData(false, ".vibe-grid-message button")]
    [InlineData(true, "#again")]
    public async Task Trying_again_asks_the_same_question_and_shows_the_rows(bool custom, string button)
    {
        RenderPage(custom);
        await Fail(0);
        page.WaitForAssertion(() => page.Find(button).ShouldNotBeNull());

        _ = page.InvokeAsync(() => page.Find(button).Click());

        page.WaitForAssertion(() => Questions.Count.ShouldBe(2));
        page.WaitForAssertion(ShouldShowASkeleton);
        Questions[1].Request.Page.ShouldBe(Questions[0].Request.Page);
        // The button is gone, so focus was moved to something that stays.
        JSInterop.VerifyFocusAsyncInvoke();

        await Answer(1, count: 10, total: 95);
        page.WaitForAssertion(() => DataRows.ShouldBe(10));
        page.FindAll("[role=alert]").ShouldBeEmpty();
    }

    [Fact]
    public async Task A_page_that_fails_leaves_the_paginator_to_go_elsewhere()
    {
        RenderPage();
        await Answer(0, count: 10, total: 95);
        page.WaitForAssertion(() => page.FindAll(".vibe-grid-pager").Count.ShouldBe(1));
        void GoTo(string number) =>
            _ = page.InvokeAsync(() =>
                page.FindAll(".vibe-grid-pager a, .vibe-grid-pager button")
                    .First(e => e.TextContent.Trim() == number)
                    .Click()
            );

        GoTo("2");
        page.WaitForAssertion(() => Questions.Count.ShouldBe(2));
        await Fail(1);
        // The rows of page 1 under the number 2 would be a lie, so they are gone.
        page.WaitForAssertion(ShouldShowTheFailure);
        page.Find(".vibe-grid-pager [aria-current=\"page\"]").TextContent.Trim().ShouldBe("2");

        GoTo("1");
        page.WaitForAssertion(() => Questions.Count.ShouldBe(3));
        await Answer(2, count: 10, total: 95);
        page.WaitForAssertion(() => DataRows.ShouldBe(10));
        page.FindAll("[role=alert]").ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_withdrawn_question_changes_nothing_however_it_ends(bool fails)
    {
        RenderPage();
        Task newer = Refresh();
        page.WaitForAssertion(() => Questions.Count.ShouldBe(2));
        await Answer(1, count: 6, total: 6);
        await newer;
        page.WaitForAssertion(() => DataRows.ShouldBe(6));

        if (fails)
        {
            await Fail(0);
        }
        else
        {
            await Answer(0, count: 0, total: 0);
        }

        page.Find("#poke").Click();
        page.Find("#poke").TextContent.ShouldBe("Poked 1");
        DataRows.ShouldBe(6);
        page.FindAll(".vibe-grid-message").ShouldBeEmpty();
        Questions.Count.ShouldBe(2);
    }

    [Fact]
    public void After_a_failed_prerender_nothing_is_kept_and_the_interactive_grid_asks()
    {
        RenderAs(interactive: false);
        page = Render<VibeGridStatesFixture>(p =>
        {
            p.Add(f => f.AnswerAtOnce, _ => throw new HttpRequestException("No server"));
            p.SetAssignedRenderMode(Interactive);
        });

        page.WaitForAssertion(ShouldShowTheFailure);
        KeptAfterPrerender<VibeGridStatesFixture.Row>().ShouldBeNull();
    }
}

/// <summary>The grid takes the exception from the page's error boundary, so it must leave a trace.</summary>
public class VibeGridFailureLogTests : GridTestBase
{
    private readonly Recorder log = new();

    // After the base has built the services, a provider can still be added to the factory.
    [Fact]
    public void A_failure_is_logged_with_its_exception()
    {
        var error = new HttpRequestException("No server");
        Services.GetRequiredService<ILoggerFactory>().AddProvider(log);

        var page = Render<VibeGridStatesFixture>(p => p.Add(f => f.AnswerAtOnce, _ => throw error));

        page.WaitForAssertion(() => page.Find("[role=alert]").ShouldNotBeNull());
        log.Errors.ShouldBe([("Vibe.UI.VibeGrid", error)]);
    }

    private sealed class Recorder : ILoggerProvider
    {
        public List<(string Category, Exception? Error)> Errors { get; } = [];

        public ILogger CreateLogger(string categoryName) => new Logger(categoryName, Errors);

        public void Dispose() { }

        private sealed class Logger(string category, List<(string, Exception?)> errors) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter
            )
            {
                if (logLevel == LogLevel.Error)
                {
                    errors.Add((category, exception));
                }
            }
        }
    }
}

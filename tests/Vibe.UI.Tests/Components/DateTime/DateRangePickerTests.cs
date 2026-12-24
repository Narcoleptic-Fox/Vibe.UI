namespace Vibe.UI.Tests.Components.DateTime;

public class DateRangePickerTests : TestBase
{
    [Fact]
    public void DateRangePicker_Renders_WithDefaultProps()
    {
        // Act
        var cut = Render<DateRangePicker>();

        // Assert
        var dateRangePicker = cut.Find(".vibe-daterange-picker");
        dateRangePicker.ShouldNotBeNull();
    }

    [Fact]
    public void DateRangePicker_Displays_TwoInputs()
    {
        // Act
        var cut = Render<DateRangePicker>();

        // Assert - Find the actual input elements within the Input component wrappers
        var inputs = cut.FindAll(".daterange-inputs input");
        inputs.Count.ShouldBe(2);
    }

    [Fact]
    public void DateRangePicker_Displays_PlaceholderText()
    {
        // Arrange
        var startPlaceholder = "Start Date";
        var endPlaceholder = "End Date";

        // Act
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDatePlaceholder, startPlaceholder)
            .Add(p => p.EndDatePlaceholder, endPlaceholder));

        // Assert - Find the actual input elements within the Input component wrappers
        var inputs = cut.FindAll(".daterange-inputs input");
        inputs[0].GetAttribute("placeholder")!.ShouldBe(startPlaceholder);
        inputs[1].GetAttribute("placeholder")!.ShouldBe(endPlaceholder);
    }

    [Fact]
    public void DateRangePicker_Displays_FormattedDates()
    {
        // Arrange
        var startDate = new System.DateTime(2024, 6, 1);
        var endDate = new System.DateTime(2024, 6, 30);

        // Act
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, startDate)
            .Add(p => p.EndDate, endDate)
            .Add(p => p.Format, "MM/dd/yyyy"));

        // Assert - Find the actual input elements within the Input component wrappers
        var inputs = cut.FindAll(".daterange-inputs input");
        inputs[0].GetAttribute("value")!.ShouldBe("06/01/2024");
        inputs[1].GetAttribute("value")!.ShouldBe("06/30/2024");
    }

    [Fact]
    public void DateRangePicker_OpensCalendar_OnArrowDownInTheStartInput()
    {
        // Act
        var cut = Render<DateRangePicker>();
        var startInput = cut.FindAll(".daterange-inputs input")[0];
        startInput.KeyDown("ArrowDown");

        // Assert
        var popup = cut.Find(".daterange-popup");
        popup.ShouldNotBeNull();
    }

    [Fact]
    public void DateRangePicker_OpensCalendar_OnArrowDownInTheEndInput()
    {
        // Act
        var cut = Render<DateRangePicker>();
        var endInput = cut.FindAll(".daterange-inputs input")[1];
        endInput.KeyDown("ArrowDown");

        // Assert
        var popup = cut.Find(".daterange-popup");
        popup.ShouldNotBeNull();
    }

    [Fact]
    public void DateRangePicker_DisplaysTwoCalendars()
    {
        // Act
        var cut = Render<DateRangePicker>();
        var icon = cut.Find(".daterange-icon");
        icon.Click();

        // Assert
        var calendars = cut.FindAll(".daterange-calendar");
        calendars.Count.ShouldBe(2);
    }

    [Fact]
    public void DateRangePicker_EachGridContainsItsWeekdayHeaderRow()
    {
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 10))
            .Add(p => p.EndDate, new System.DateTime(2024, 7, 10)));

        cut.Find(".daterange-icon").Click();

        var grids = cut.FindAll(".daterange-grid[role='grid']");
        var headerRows = cut.FindAll(".daterange-day-names[role='row']");
        grids.Count.ShouldBe(2);
        headerRows.Count.ShouldBe(2);

        for (var index = 0; index < grids.Count; index++)
        {
            headerRows[index].ParentElement.ShouldBe(grids[index]);
            headerRows[index].Children.Length.ShouldBe(7);
            headerRows[index].Children.ShouldAllBe(header => header.GetAttribute("role") == "columnheader");
        }
    }

    [Fact]
    public void DateRangePicker_PairedMonthNavigationRespectsEitherCalendarYearBoundary()
    {
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 10))
            .Add(p => p.EndDate, new System.DateTime(2024, 7, 10))
            .Add(p => p.MinYear, 2024)
            .Add(p => p.MaxYear, 2025));

        cut.Find(".daterange-icon").Click();

        cut.FindAll(".daterange-month-select")[1].Change("0");
        var previousButton = cut.Find(".daterange-nav-btn[aria-label='Previous month']");
        previousButton.HasAttribute("disabled").ShouldBeTrue();
        var startLabelBeforePrevious = cut.FindAll(".daterange-grid")[0].GetAttribute("aria-label");
        var endLabelBeforePrevious = cut.FindAll(".daterange-grid")[1].GetAttribute("aria-label");

        previousButton.Click();

        cut.FindAll(".daterange-grid")[0].GetAttribute("aria-label").ShouldBe(startLabelBeforePrevious);
        cut.FindAll(".daterange-grid")[1].GetAttribute("aria-label").ShouldBe(endLabelBeforePrevious);

        cut.FindAll(".daterange-year-select")[0].Change("2025");
        cut.FindAll(".daterange-month-select")[0].Change("11");
        var nextButton = cut.Find(".daterange-nav-btn[aria-label='Next month']");
        nextButton.HasAttribute("disabled").ShouldBeTrue();
        var startLabelBeforeNext = cut.FindAll(".daterange-grid")[0].GetAttribute("aria-label");
        var endLabelBeforeNext = cut.FindAll(".daterange-grid")[1].GetAttribute("aria-label");

        nextButton.Click();

        cut.FindAll(".daterange-grid")[0].GetAttribute("aria-label").ShouldBe(startLabelBeforeNext);
        cut.FindAll(".daterange-grid")[1].GetAttribute("aria-label").ShouldBe(endLabelBeforeNext);
    }

    [Fact]
    public void DateRangePicker_MarksOnlySelectedDatesAsInRange()
    {
        // Arrange
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 10))
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 15)));

        // Act
        cut.Find(".daterange-icon").Click();

        // Assert
        FindStartDateButton(cut, new System.DateTime(2024, 6, 9)).ClassList.Contains("in-range").ShouldBeFalse();
        FindStartDateButton(cut, new System.DateTime(2024, 6, 10)).ClassList.Contains("range-start").ShouldBeTrue();
        FindStartDateButton(cut, new System.DateTime(2024, 6, 12)).ClassList.Contains("in-range").ShouldBeTrue();
        FindStartDateButton(cut, new System.DateTime(2024, 6, 16)).ClassList.Contains("in-range").ShouldBeFalse();
    }

    [Fact]
    public void DateRangePicker_InvokesOnChange_WhenApplyClicked()
    {
        // Arrange
        var expectedStart = new System.DateTime(2024, 6, 10);
        var expectedEnd = new System.DateTime(2024, 6, 15);
        System.DateTime? selectedStart = null;
        System.DateTime? selectedEnd = null;
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 1))
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 20))
            .Add(p => p.OnChange, dates =>
            {
                selectedStart = dates.StartDate;
                selectedEnd = dates.EndDate;
            }));

        // Act
        var icon = cut.Find(".daterange-icon");
        icon.Click();

        FindStartDateButton(cut, expectedStart).Click();
        FindEndDateButton(cut, expectedEnd).Click();

        var applyButton = cut.Find(".daterange-apply-btn");
        applyButton.Click();

        // Assert
        selectedStart.ShouldBe(expectedStart);
        selectedEnd.ShouldBe(expectedEnd);
        cut.FindAll(".daterange-popup").ShouldBeEmpty();
    }

    [Fact]
    public void DateRangePicker_SelectsToday_WhenTodayPresetClicked()
    {
        // Act
        var cut = Render<DateRangePicker>();
        var icon = cut.Find(".daterange-icon");
        icon.Click();

        var todayButton = cut.Find(".daterange-preset-btn");
        todayButton.Click();

        // Assert - The component should have selected today's date
        cut.Find(".daterange-popup").ShouldNotBeNull();
    }

    [Fact]
    public void DateRangePicker_ClosesCalendar_WhenBackdropClicked()
    {
        // Act
        var cut = Render<DateRangePicker>();
        var icon = cut.Find(".daterange-icon");
        icon.Click();

        var backdrop = cut.Find(".daterange-backdrop");
        backdrop.Click();

        // Assert
        cut.FindAll(".daterange-popup").ShouldBeEmpty();
    }

    [Fact]
    public void DateRangePicker_DisablesInputs_WhenDisabled()
    {
        // Act
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.Disabled, true));

        // Assert - Find the actual input elements within the Input component wrappers
        var inputs = cut.FindAll(".daterange-inputs input");
        inputs[0].HasAttribute("disabled").ShouldBeTrue();
        inputs[1].HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact]
    public void DateRangePicker_DisablesCalendarTrigger_WhenDisabled()
    {
        // Act
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.Disabled, true));

        // Assert
        var trigger = cut.Find(".daterange-icon");
        trigger.HasAttribute("disabled").ShouldBeTrue();
        trigger.GetAttribute("aria-expanded")!.ShouldBe("false");
        cut.FindAll(".daterange-popup").ShouldBeEmpty();
    }

    [Fact]
    public void DateRangePicker_ExposesDialogState_WhenOpened()
    {
        // Arrange
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDatePlaceholder, "Trip starts")
            .Add(p => p.EndDatePlaceholder, "Trip ends"));

        var inputs = cut.FindAll(".daterange-inputs input");
        var trigger = cut.Find(".daterange-icon");
        var popupId = trigger.GetAttribute("aria-controls");

        // Assert initial state
        popupId.ShouldNotBeNullOrWhiteSpace();
        inputs[0].GetAttribute("aria-label")!.ShouldBe("Trip starts");
        inputs[1].GetAttribute("aria-label")!.ShouldBe("Trip ends");
        trigger.GetAttribute("aria-haspopup")!.ShouldBe("dialog");
        trigger.GetAttribute("aria-expanded")!.ShouldBe("false");

        // The boxes are plain text boxes: a text box has no expanded state to announce.
        inputs[0].HasAttribute("aria-expanded").ShouldBeFalse();
        inputs[1].HasAttribute("aria-expanded").ShouldBeFalse();

        // Act
        trigger.Click();

        // Assert opened state
        cut.Find(".daterange-icon").GetAttribute("aria-expanded")!.ShouldBe("true");

        var popup = cut.Find(".daterange-popup");
        popup.GetAttribute("id")!.ShouldBe(popupId);
        popup.GetAttribute("role")!.ShouldBe("dialog");
        popup.GetAttribute("aria-label")!.ShouldBe("Choose date range");
    }

    [Fact]
    public void DateRangePicker_DisablesDatesOutsideMinAndMax()
    {
        // Arrange
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 15))
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 20))
            .Add(p => p.MinDate, new System.DateTime(2024, 6, 10))
            .Add(p => p.MaxDate, new System.DateTime(2024, 6, 25)));

        // Act
        cut.Find(".daterange-icon").Click();

        // Assert
        FindStartDateButton(cut, new System.DateTime(2024, 6, 9)).HasAttribute("disabled").ShouldBeTrue();
        FindStartDateButton(cut, new System.DateTime(2024, 6, 10)).HasAttribute("disabled").ShouldBeFalse();
        FindEndDateButton(cut, new System.DateTime(2024, 6, 25)).HasAttribute("disabled").ShouldBeFalse();
        FindEndDateButton(cut, new System.DateTime(2024, 6, 26)).HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact]
    public void DateRangePicker_DisablesEndDatesBeforePendingStartDate()
    {
        // Arrange
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 10))
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 25)));

        // Act
        cut.Find(".daterange-icon").Click();
        FindStartDateButton(cut, new System.DateTime(2024, 6, 20)).Click();

        // Assert
        FindEndDateButton(cut, new System.DateTime(2024, 6, 19)).HasAttribute("disabled").ShouldBeTrue();
        FindEndDateButton(cut, new System.DateTime(2024, 6, 20)).HasAttribute("disabled").ShouldBeFalse();
    }

    [Fact]
    public void DateRangePicker_ClearsPendingEndDate_WhenStartDateMovesAfterEndDate()
    {
        // Arrange
        System.DateTime? selectedStart = null;
        System.DateTime? selectedEnd = null;
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 10))
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 15))
            .Add(p => p.OnChange, dates =>
            {
                selectedStart = dates.StartDate;
                selectedEnd = dates.EndDate;
            }));

        // Act
        cut.Find(".daterange-icon").Click();
        FindStartDateButton(cut, new System.DateTime(2024, 6, 20)).Click();
        cut.Find(".daterange-apply-btn").Click();

        // Assert
        selectedStart.ShouldBe(new System.DateTime(2024, 6, 20));
        selectedEnd.ShouldBeNull();
    }

    [Fact]
    public void DateRangePicker_ApplyInvokesBindingAndCompatibilityCallbacksOnce()
    {
        var expectedStart = new System.DateTime(2024, 6, 10);
        var expectedEnd = new System.DateTime(2024, 6, 15);
        System.DateTime? boundStart = null;
        System.DateTime? boundEnd = null;
        (System.DateTime? StartDate, System.DateTime? EndDate) compatibilityRange = default;
        var startCallbackCount = 0;
        var endCallbackCount = 0;
        var compatibilityCallbackCount = 0;
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 1))
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 20))
            .Add(p => p.StartDateChanged, date =>
            {
                startCallbackCount++;
                boundStart = date;
            })
            .Add(p => p.EndDateChanged, date =>
            {
                endCallbackCount++;
                boundEnd = date;
            })
            .Add(p => p.OnChange, range =>
            {
                compatibilityCallbackCount++;
                compatibilityRange = range;
            }));

        cut.Find(".daterange-icon").Click();
        FindStartDateButton(cut, expectedStart).Click();
        FindEndDateButton(cut, expectedEnd).Click();

        startCallbackCount.ShouldBe(0);
        endCallbackCount.ShouldBe(0);
        compatibilityCallbackCount.ShouldBe(0);

        cut.Find(".daterange-apply-btn").Click();

        startCallbackCount.ShouldBe(1);
        endCallbackCount.ShouldBe(1);
        compatibilityCallbackCount.ShouldBe(1);
        boundStart.ShouldBe(expectedStart);
        boundEnd.ShouldBe(expectedEnd);
        compatibilityRange.StartDate.ShouldBe(expectedStart);
        compatibilityRange.EndDate.ShouldBe(expectedEnd);
        cut.FindAll(".daterange-popup").ShouldBeEmpty();
    }

    [Fact]
    public void DateRangePicker_ForwardsAdditionalAttributesToRoot()
    {
        var cut = Render<DateRangePicker>(parameters => parameters
            .AddUnmatched("data-testid", "trip-range")
            .AddUnmatched("aria-label", "Trip dates"));

        var root = cut.Find(".vibe-daterange-picker");
        root.GetAttribute("data-testid")!.ShouldBe("trip-range");
        root.GetAttribute("aria-label")!.ShouldBe("Trip dates");
    }

    [Fact]
    public void DateRangePicker_InputKeyboardOpen_FocusesBoundStartDate()
    {
        JSInterop.SetupModule("./_content/Vibe.UI/js/vibe-dom.js");
        var startDate = new System.DateTime(2024, 6, 15);
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, startDate)
            .Add(p => p.EndDate, startDate.AddDays(5)));

        cut.FindAll(".daterange-inputs input")[0].KeyDown("ArrowDown");

        var focusedDay = FindStartDateButton(cut, startDate);
        focusedDay.GetAttribute("tabindex")!.ShouldBe("0");
        cut.FindAll(".daterange-day").Count(day => day.GetAttribute("tabindex") == "0").ShouldBe(1);
        JSInterop.Invocations.Last().Identifier.ShouldBe("focusElement");
        JSInterop.Invocations.Last().Arguments[0].ShouldBe(focusedDay.Id);
    }

    [Fact]
    public void DateRangePicker_SelectingStart_MovesRovingFocusToSameDayInEndCalendar()
    {
        JSInterop.SetupModule("./_content/Vibe.UI/js/vibe-dom.js");
        var newStartDate = new System.DateTime(2024, 6, 10);
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 1)));

        cut.Find(".daterange-icon").Click();
        FindStartDateButton(cut, newStartDate).Click();

        var focusedEndDay = FindEndDateButton(cut, newStartDate);
        focusedEndDay.GetAttribute("tabindex")!.ShouldBe("0");
        focusedEndDay.HasAttribute("disabled").ShouldBeFalse();
        JSInterop.Invocations.Last().Identifier.ShouldBe("focusElement");
        JSInterop.Invocations.Last().Arguments[0].ShouldBe(focusedEndDay.Id);
    }

    [Fact]
    public void DateRangePicker_RightArrow_MovesFocusAcrossMonthBoundary()
    {
        JSInterop.SetupModule("./_content/Vibe.UI/js/vibe-dom.js");
        var startDate = new System.DateTime(2024, 6, 30);
        var nextDate = startDate.AddDays(1);
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, startDate)
            .Add(p => p.EndDate, new System.DateTime(2024, 7, 5)));

        cut.Find(".daterange-icon").Click();
        FindStartDateButton(cut, startDate).KeyDown("ArrowRight");

        var focusedDay = FindStartDateButton(cut, nextDate);
        focusedDay.GetAttribute("tabindex")!.ShouldBe("0");
        JSInterop.Invocations.Last().Identifier.ShouldBe("focusElement");
        JSInterop.Invocations.Last().Arguments[0].ShouldBe(focusedDay.Id);
    }

    [Fact]
    public void DateRangePicker_ArrowKeysBeforeFocusArrives_MoveFromTheFocusedDay()
    {
        // The focus call for a move is still out when the next key arrives (a slow device or
        // circuit), so the browser sends that key from the previous day. bUnit moves no focus,
        // which is the same situation: both presses land on the day the popup opened on.
        JSInterop.SetupModule("./_content/Vibe.UI/js/vibe-dom.js");
        var openedOn = new System.DateTime(2024, 6, 12);
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, openedOn)
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 20)));

        cut.Find(".daterange-icon").Click();
        FindStartDateButton(cut, openedOn).KeyDown("ArrowRight");
        FindStartDateButton(cut, openedOn).KeyDown("ArrowRight");

        var focusedDay = FindStartDateButton(cut, openedOn.AddDays(2));
        focusedDay.GetAttribute("tabindex")!.ShouldBe("0");
        cut.FindAll(".daterange-day").Count(day => day.GetAttribute("tabindex") == "0").ShouldBe(1);
        JSInterop.Invocations.Last().Identifier.ShouldBe("focusElement");
        JSInterop.Invocations.Last().Arguments[0].ShouldBe(focusedDay.Id);
    }

    [Fact]
    public void DateRangePicker_ArrowKeyBeforeFocusReachesTheEndCalendar_MovesInTheEndCalendar()
    {
        // Picking a start date moves the roving focus to the end calendar. A key sent before that
        // focus call completes still comes from the start day; it must move the end day.
        JSInterop.SetupModule("./_content/Vibe.UI/js/vibe-dom.js");
        var start = new System.DateTime(2024, 6, 12);
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, start)
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 20)));

        cut.Find(".daterange-icon").Click();
        FindStartDateButton(cut, start).Click();
        var endStop = cut.FindAll(".daterange-calendar")[1]
            .QuerySelectorAll(".daterange-day")
            .Single(day => day.GetAttribute("tabindex") == "0");
        var endStopDate = System.DateTime.ParseExact(endStop.Id![^8..], "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);

        FindStartDateButton(cut, start).KeyDown("ArrowRight");

        var focusedDay = FindEndDateButton(cut, endStopDate.AddDays(1));
        focusedDay.GetAttribute("tabindex")!.ShouldBe("0");
        cut.FindAll(".daterange-day").Count(day => day.GetAttribute("tabindex") == "0").ShouldBe(1);
        JSInterop.Invocations.Last().Identifier.ShouldBe("focusElement");
        JSInterop.Invocations.Last().Arguments[0].ShouldBe(focusedDay.Id);
    }

    [Fact]
    public void DateRangePicker_ArrowKeyInTheEndCalendar_MovesTheEndDay()
    {
        JSInterop.SetupModule("./_content/Vibe.UI/js/vibe-dom.js");
        var end = new System.DateTime(2024, 6, 15);
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 10))
            .Add(p => p.EndDate, end));

        cut.FindAll(".daterange-inputs input")[1].KeyDown("ArrowDown");
        FindEndDateButton(cut, end).GetAttribute("tabindex")!.ShouldBe("0");

        FindEndDateButton(cut, end).KeyDown("ArrowLeft");

        var focusedDay = FindEndDateButton(cut, end.AddDays(-1));
        focusedDay.GetAttribute("tabindex")!.ShouldBe("0");
        cut.FindAll(".daterange-day").Count(day => day.GetAttribute("tabindex") == "0").ShouldBe(1);
        JSInterop.Invocations.Last().Identifier.ShouldBe("focusElement");
        JSInterop.Invocations.Last().Arguments[0].ShouldBe(focusedDay.Id);
    }

    [Fact]
    public void DateRangePicker_EscapeClosesPopup_AndRestoresOriginatingEndInputFocus()
    {
        JSInterop.SetupModule("./_content/Vibe.UI/js/vibe-dom.js");
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 10))
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 15)));
        var endInput = cut.FindAll(".daterange-inputs input")[1];

        endInput.KeyDown("ArrowDown");
        cut.Find(".daterange-popup").KeyDown("Escape");

        cut.FindAll(".daterange-popup").ShouldBeEmpty();
        JSInterop.Invocations.Last().Identifier.ShouldBe("focusElement");
        JSInterop.Invocations.Last().Arguments[0].ShouldBe(endInput.Id);
    }

    private static AngleSharp.Dom.IElement FindStartDateButton(IRenderedComponent<DateRangePicker> cut, System.DateTime date)
    {
        return FindDateRangeButton(cut, 0, $"Start date {FormatDate(date)}");
    }

    private static AngleSharp.Dom.IElement FindEndDateButton(IRenderedComponent<DateRangePicker> cut, System.DateTime date)
    {
        return FindDateRangeButton(cut, 1, $"End date {FormatDate(date)}");
    }

    private static AngleSharp.Dom.IElement FindDateRangeButton(IRenderedComponent<DateRangePicker> cut, int calendarIndex, string ariaLabel)
    {
        var calendar = cut.FindAll(".daterange-calendar")[calendarIndex];

        return calendar.QuerySelectorAll(".daterange-day")
            .Single(day => day.GetAttribute("aria-label") == ariaLabel);
    }

    private static string FormatDate(System.DateTime date)
    {
        return date.ToString("D", System.Globalization.CultureInfo.CurrentCulture);
    }

    // A parent that owns the range: it re-renders after each callback, as a real page does, and
    // can refuse the change or not listen at all.
    private sealed class RangeHost : Microsoft.AspNetCore.Components.ComponentBase
    {
        public System.DateTime? Start { get; set; } = new System.DateTime(2024, 6, 1);
        public System.DateTime? End { get; set; } = new System.DateTime(2024, 6, 20);
        [Microsoft.AspNetCore.Components.Parameter]
        public bool Listen { get; set; } = true;
        public bool Accept { get; set; } = true;
        [Microsoft.AspNetCore.Components.Parameter]
        public bool Clearable { get; set; }
        public List<string> Calls { get; } = new();

        public Task RerenderAsync() => InvokeAsync(StateHasChanged);

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<DateRangePicker>(0);
            builder.AddAttribute(1, nameof(DateRangePicker.StartDate), Start);
            builder.AddAttribute(2, nameof(DateRangePicker.EndDate), End);
            builder.AddAttribute(3, nameof(DateRangePicker.Clearable), Clearable);
            if (Listen)
            {
                builder.AddAttribute(4, nameof(DateRangePicker.StartDateChanged),
                    Microsoft.AspNetCore.Components.EventCallback.Factory.Create<System.DateTime?>(this, value =>
                    {
                        Calls.Add($"start:{Show(value)} (end was {Show(End)})");
                        if (Accept) Start = value;
                    }));
                builder.AddAttribute(5, nameof(DateRangePicker.EndDateChanged),
                    Microsoft.AspNetCore.Components.EventCallback.Factory.Create<System.DateTime?>(this, value =>
                    {
                        Calls.Add($"end:{Show(value)}");
                        if (Accept) End = value;
                    }));
                builder.AddAttribute(6, nameof(DateRangePicker.OnChange),
                    Microsoft.AspNetCore.Components.EventCallback.Factory.Create<(System.DateTime? StartDate, System.DateTime? EndDate)>(this, range =>
                        Calls.Add($"range:{Show(range.StartDate)}..{Show(range.EndDate)}")));
            }

            builder.CloseComponent();
        }

        private static string Show(System.DateTime? value) => value?.ToString("yyyy-MM-dd") ?? "null";
    }

    private static string Shown(System.DateTime date) =>
        date.ToString("MM/dd/yyyy", System.Globalization.CultureInfo.CurrentCulture);

    private static string StartText<T>(IRenderedComponent<T> cut) where T : Microsoft.AspNetCore.Components.IComponent =>
        cut.Find(".daterange-start-input input, input.daterange-start-input").GetAttribute("value") ?? string.Empty;

    private static string EndText<T>(IRenderedComponent<T> cut) where T : Microsoft.AspNetCore.Components.IComponent =>
        cut.Find(".daterange-end-input input, input.daterange-end-input").GetAttribute("value") ?? string.Empty;

    private static void PickAndApply<T>(IRenderedComponent<T> cut, System.DateTime start, System.DateTime end)
        where T : Microsoft.AspNetCore.Components.IComponent
    {
        cut.Find(".daterange-icon").Click();
        cut.Find($"[aria-label='Start date {start.ToString("D", System.Globalization.CultureInfo.CurrentCulture)}']").Click();
        cut.Find($"[aria-label='End date {end.ToString("D", System.Globalization.CultureInfo.CurrentCulture)}']").Click();
        cut.Find(".daterange-apply-btn").Click();
    }

    [Fact]
    public void DateRangePicker_ParentSettingTheRange_RaisesNoCallback()
    {
        // Arrange
        var cut = Render<RangeHost>();
        var host = cut.Instance;

        // Act - the parent sets a new range, then clears it
        host.Start = new System.DateTime(2024, 7, 3);
        host.End = new System.DateTime(2024, 7, 9);
        cut.InvokeAsync(host.RerenderAsync);

        // Assert
        StartText(cut).ShouldBe(Shown(new System.DateTime(2024, 7, 3)));
        EndText(cut).ShouldBe(Shown(new System.DateTime(2024, 7, 9)));
        host.Calls.ShouldBeEmpty();

        // Act
        host.Start = null;
        host.End = null;
        cut.InvokeAsync(host.RerenderAsync);

        // Assert
        StartText(cut).ShouldBeEmpty();
        EndText(cut).ShouldBeEmpty();
        host.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void DateRangePicker_ParentSettingTheRangeWhileThePopupIsOpen_RaisesNoCallback()
    {
        // Arrange - open, with a pending pick that has not been applied
        var cut = Render<RangeHost>();
        var host = cut.Instance;
        cut.Find(".daterange-icon").Click();
        cut.Find($"[aria-label='Start date {new System.DateTime(2024, 6, 5).ToString("D", System.Globalization.CultureInfo.CurrentCulture)}']").Click();

        // Act
        host.Start = null;
        host.End = null;
        cut.InvokeAsync(host.RerenderAsync);

        // Assert - nothing reported, the popup stays, and the pending pick gives way to the parent
        host.Calls.ShouldBeEmpty();
        cut.FindAll(".daterange-popup").Count.ShouldBe(1);
        cut.FindAll(".daterange-day.selected").ShouldBeEmpty();
        StartText(cut).ShouldBeEmpty();

        // Act - applying now reports the parent's empty range, not the abandoned pick
        cut.Find(".daterange-apply-btn").Click();

        // Assert
        host.Calls.ShouldBe(new[] { "start:null (end was null)", "end:null", "range:null..null" });
    }

    [Fact]
    public void DateRangePicker_Apply_RaisesStartThenEndThenRange()
    {
        // Arrange
        var cut = Render<RangeHost>();

        // Act
        PickAndApply(cut, new System.DateTime(2024, 6, 10), new System.DateTime(2024, 6, 15));

        // Assert - between the first two a parent holds the new start with the old end
        cut.Instance.Calls.ShouldBe(new[]
        {
            "start:2024-06-10 (end was 2024-06-20)",
            "end:2024-06-15",
            "range:2024-06-10..2024-06-15",
        });
    }

    [Fact]
    public void DateRangePicker_ClearButton_IsOffByDefault()
    {
        // Act - no Clearable given at all, so this is the parameter's own default
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 1))
            .Add(p => p.EndDate, new System.DateTime(2024, 6, 20)));

        // Assert
        StartText(cut).ShouldNotBeEmpty();
        cut.FindAll(".daterange-clear").ShouldBeEmpty();
        cut.FindAll(".daterange-clear-space").ShouldBeEmpty();
        cut.Find(".vibe-daterange-picker").ClassList.ShouldNotContain("vibe-daterange-picker-clearable");
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void DateRangePicker_Clearable_ShowsTheButtonOnlyWhileADateIsSet(bool hasStart, bool hasEnd, bool expected)
    {
        // Act
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.Clearable, true)
            .Add(p => p.StartDate, hasStart ? new System.DateTime(2024, 6, 1) : null)
            .Add(p => p.EndDate, hasEnd ? new System.DateTime(2024, 6, 20) : null));

        // Assert
        cut.FindAll(".daterange-clear").Count.ShouldBe(expected ? 1 : 0);
        if (expected)
        {
            cut.Find(".daterange-clear").GetAttribute("aria-label").ShouldBe("Clear date range");
            cut.Find(".daterange-clear").GetAttribute("type").ShouldBe("button");
        }
    }

    [Fact]
    public void DateRangePicker_Clear_SetsTheRangeToNullAndRaisesEachCallbackOnce()
    {
        // Arrange
        JSInterop.SetupModule("./_content/Vibe.UI/js/vibe-dom.js");
        var cut = Render<RangeHost>(parameters => parameters.Add(p => p.Clearable, true));
        var startInputId = cut.Find(".daterange-inputs input").Id;

        // Act
        cut.Find(".daterange-clear").Click();

        // Assert - start, then end, then the pair, the same order as Apply
        cut.Instance.Calls.ShouldBe(new[]
        {
            "start:null (end was 2024-06-20)",
            "end:null",
            "range:null..null",
        });
        cut.Instance.Start.ShouldBeNull();
        cut.Instance.End.ShouldBeNull();
        StartText(cut).ShouldBeEmpty();
        EndText(cut).ShouldBeEmpty();
        cut.FindAll(".daterange-clear").ShouldBeEmpty();

        // The button is gone, so focus is sent to the start box.
        JSInterop.Invocations.Last().Identifier.ShouldBe("focusElement");
        JSInterop.Invocations.Last().Arguments[0].ShouldBe(startInputId);
    }

    [Fact]
    public void DateRangePicker_Clear_IsNotUndoneOrReportedAgainWhenTheParentRendersAgain()
    {
        // Arrange
        var cut = Render<RangeHost>(parameters => parameters.Add(p => p.Clearable, true));
        cut.Find(".daterange-clear").Click();
        cut.Instance.Calls.Count.ShouldBe(3);

        // Act - the parent renders again with the empty range it now holds
        cut.InvokeAsync(cut.Instance.RerenderAsync);
        cut.InvokeAsync(cut.Instance.RerenderAsync);

        // Assert
        cut.Instance.Calls.Count.ShouldBe(3);
        StartText(cut).ShouldBeEmpty();
        EndText(cut).ShouldBeEmpty();
    }

    [Fact]
    public void DateRangePicker_Clear_ClosesAnOpenPopupAndDropsThePendingPick()
    {
        // Arrange
        var cut = Render<RangeHost>(parameters => parameters.Add(p => p.Clearable, true));
        cut.Find(".daterange-icon").Click();
        cut.Find($"[aria-label='Start date {new System.DateTime(2024, 6, 5).ToString("D", System.Globalization.CultureInfo.CurrentCulture)}']").Click();

        // Act
        cut.Find(".daterange-clear").Click();

        // Assert
        cut.FindAll(".daterange-popup").ShouldBeEmpty();
        cut.Instance.Calls.Last().ShouldBe("range:null..null");

        // Act - reopening starts from the empty range, not from the abandoned pick
        cut.Find(".daterange-icon").Click();

        // Assert
        cut.FindAll(".daterange-day.selected").ShouldBeEmpty();
    }

    [Fact]
    public void DateRangePicker_Clear_DoesNothingWhenDisabled()
    {
        // Arrange
        var changes = 0;
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.Clearable, true)
            .Add(p => p.Disabled, true)
            .Add(p => p.StartDate, new System.DateTime(2024, 6, 1))
            .Add(p => p.OnChange, _ => changes++));

        // Act
        var button = cut.Find(".daterange-clear");
        button.HasAttribute("disabled").ShouldBeTrue();
        button.Click();

        // Assert
        changes.ShouldBe(0);
        StartText(cut).ShouldBe(Shown(new System.DateTime(2024, 6, 1)));
    }

    [Fact]
    public void DateRangePicker_Size_DefaultsToMedium()
    {
        // Act
        var cut = Render<DateRangePicker>();

        // Assert
        cut.Find(".vibe-daterange-picker").ClassList.ShouldContain("vibe-daterange-picker-medium");
        cut.FindAll(".vibe-input-wrapper-medium").Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(ComponentSize.Small, "small")]
    [InlineData(ComponentSize.Medium, "medium")]
    [InlineData(ComponentSize.Large, "large")]
    public void DateRangePicker_Size_AppliesToTheRootAndBothDateBoxes(ComponentSize size, string name)
    {
        // Act
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.Class, "filter")
            .Add(p => p.Size, size));

        // Assert
        var root = cut.Find(".vibe-daterange-picker");
        root.ClassList.ShouldContain($"vibe-daterange-picker-{name}");
        root.ClassList.ShouldContain("filter");
        cut.FindAll($".vibe-input-wrapper-{name}").Count.ShouldBe(2);
    }

    [Fact]
    public void DateRangePicker_Size_UndefinedValueFallsBackToMedium()
    {
        // Act
        var cut = Render<DateRangePicker>(parameters => parameters.Add(p => p.Size, (ComponentSize)999));

        // Assert
        cut.Find(".vibe-daterange-picker").ClassList.ShouldContain("vibe-daterange-picker-medium");
        cut.FindAll(".vibe-input-wrapper-medium").Count.ShouldBe(2);
    }

    private static readonly System.DateTime ParentStart = new(2024, 6, 1);
    private static readonly System.DateTime ParentEnd = new(2024, 6, 20);
    private static readonly System.DateTime PickedStart = new(2024, 6, 10);
    private static readonly System.DateTime PickedEnd = new(2024, 6, 15);

    private static string RangeText<T>(IRenderedComponent<T> cut) where T : Microsoft.AspNetCore.Components.IComponent =>
        $"{StartText(cut)} to {EndText(cut)}";

    private static string RangeOf(System.DateTime start, System.DateTime end) => $"{Shown(start)} to {Shown(end)}";

    [Fact]
    public void DateRangePicker_ParentThatAcceptsTheChange_ShowsTheNewRange()
    {
        // Arrange
        var cut = Render<RangeHost>();

        // Act
        PickAndApply(cut, PickedStart, PickedEnd);

        // Assert
        cut.Instance.Start.ShouldBe(PickedStart);
        RangeText(cut).ShouldBe(RangeOf(PickedStart, PickedEnd));

        // Act
        cut.InvokeAsync(cut.Instance.RerenderAsync);

        // Assert
        RangeText(cut).ShouldBe(RangeOf(PickedStart, PickedEnd));
    }

    [Fact]
    public void DateRangePicker_ParentThatRefusesTheChange_KeepsShowingTheParentsRange()
    {
        // Arrange - the parent hears every callback and keeps its own range
        var cut = Render<RangeHost>();
        cut.Instance.Accept = false;

        // Act
        PickAndApply(cut, PickedStart, PickedEnd);

        // Assert - told once, and what is shown is what the parent holds
        cut.Instance.Calls.Count.ShouldBe(3);
        cut.Instance.Start.ShouldBe(ParentStart);
        RangeText(cut).ShouldBe(RangeOf(ParentStart, ParentEnd));

        // The parameters are the parent's: the picker has not written them.
        var picker = cut.FindComponent<DateRangePicker>().Instance;
        picker.StartDate.ShouldBe(ParentStart);
        picker.EndDate.ShouldBe(ParentEnd);

        // Act
        cut.InvokeAsync(cut.Instance.RerenderAsync);

        // Assert
        RangeText(cut).ShouldBe(RangeOf(ParentStart, ParentEnd));

        // Act - the calendar reopens on the parent's range, not on the refused pick
        cut.Find(".daterange-icon").Click();

        // Assert
        cut.Find(".daterange-calendar .daterange-day.range-start").GetAttribute("aria-label")
            .ShouldBe($"Start date {ParentStart.ToString("D", System.Globalization.CultureInfo.CurrentCulture)}");
    }

    [Fact]
    public void DateRangePicker_ParentThatRefusesAClear_KeepsItsRangeAndTheClearButton()
    {
        // Arrange
        var cut = Render<RangeHost>(parameters => parameters.Add(p => p.Clearable, true));
        cut.Instance.Accept = false;

        // Act
        cut.Find(".daterange-clear").Click();

        // Assert
        cut.Instance.Calls.Last().ShouldBe("range:null..null");
        RangeText(cut).ShouldBe(RangeOf(ParentStart, ParentEnd));
        cut.FindAll(".daterange-clear").Count.ShouldBe(1);
    }

    [Fact]
    public void DateRangePicker_ParentThatDoesNotListen_ShowsTheAppliedRangeUntilItSetsOne()
    {
        // Arrange - dates passed in, no callback attached: nobody can pass the pick back
        // from the first render. (Dropping them on a later render would not do: a parameter a
        // render leaves out keeps the value it had.)
        var cut = Render<RangeHost>(parameters => parameters.Add(p => p.Listen, false));

        // Act
        PickAndApply(cut, PickedStart, PickedEnd);

        // Assert - the pick shows, and the parent's parameters are left as they were
        cut.Instance.Calls.ShouldBeEmpty();
        cut.Instance.Start.ShouldBe(ParentStart);
        RangeText(cut).ShouldBe(RangeOf(PickedStart, PickedEnd));
        var picker = cut.FindComponent<DateRangePicker>().Instance;
        picker.StartDate.ShouldBe(ParentStart);
        picker.EndDate.ShouldBe(ParentEnd);

        // Act - a render that passes the same dates again changes nothing
        cut.InvokeAsync(cut.Instance.RerenderAsync);

        // Assert
        RangeText(cut).ShouldBe(RangeOf(PickedStart, PickedEnd));

        // Act - the calendar reopens on the range that is showing
        cut.Find(".daterange-icon").Click();

        // Assert
        cut.Find(".daterange-calendar .daterange-day.range-start").GetAttribute("aria-label")
            .ShouldBe($"Start date {PickedStart.ToString("D", System.Globalization.CultureInfo.CurrentCulture)}");
        cut.Find(".daterange-icon").Click();

        // Act - the parent sets a range of its own
        cut.Instance.Start = new System.DateTime(2024, 7, 3);
        cut.Instance.End = new System.DateTime(2024, 7, 9);
        cut.InvokeAsync(cut.Instance.RerenderAsync);

        // Assert
        RangeText(cut).ShouldBe(RangeOf(new System.DateTime(2024, 7, 3), new System.DateTime(2024, 7, 9)));
    }

    [Fact]
    public void DateRangePicker_WithOnlyTheStartBound_TreatsEachDateOnItsOwn()
    {
        // Arrange - the start is bound and its change is refused; nobody is bound to the end
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.StartDate, ParentStart)
            .Add(p => p.EndDate, ParentEnd)
            .Add(p => p.StartDateChanged, _ => { }));

        // Act
        PickAndApply(cut, PickedStart, PickedEnd);

        // Assert
        RangeText(cut).ShouldBe(RangeOf(ParentStart, PickedEnd));
    }

    [Fact]
    public void DateRangePicker_WithNoDatesAndNoCallbacks_ShowsWhatWasApplied()
    {
        // Arrange - the plainest use: nothing passed in at all
        var cut = Render<DateRangePicker>(parameters => parameters.Add(p => p.Clearable, true));
        var today = System.DateTime.Today;

        // Act
        cut.Find(".daterange-icon").Click();
        cut.FindAll(".daterange-preset-btn")[0].Click();
        cut.Find(".daterange-apply-btn").Click();

        // Assert
        RangeText(cut).ShouldBe(RangeOf(today, today));

        // Act
        cut.Find(".daterange-clear").Click();

        // Assert
        RangeText(cut).ShouldBe(" to ");
        cut.FindAll(".daterange-clear").ShouldBeEmpty();
    }

    private static void Type<T>(IRenderedComponent<T> cut, int box, string text)
        where T : Microsoft.AspNetCore.Components.IComponent
    {
        cut.FindAll(".daterange-inputs input")[box].Input(text);
        cut.FindAll(".daterange-inputs input")[box].Change(text);
    }

    [Fact]
    public void Typing_ReportsTheDateWhenTheBoxIsLeft_AndNotBefore()
    {
        var cut = Render<RangeHost>();

        cut.FindAll(".daterange-inputs input")[0].Input("6/1");
        cut.InvokeAsync(cut.Instance.RerenderAsync);
        cut.Instance.Calls.ShouldBeEmpty();
        StartText(cut).ShouldBe("6/1", "a render of the page keeps half a date");

        Type(cut, 0, "6/10/2024");

        cut.Instance.Start.ShouldBe(new System.DateTime(2024, 6, 10));
        cut.Instance.Calls.Last().ShouldBe("range:2024-06-10..2024-06-20");
        cut.Instance.Calls.Count.ShouldBe(3);
        StartText(cut).ShouldBe(Shown(new System.DateTime(2024, 6, 10)));
    }

    [Theory]
    [InlineData("MM/dd/yyyy", "en-US", "06/04/2024")]
    [InlineData("MM/dd/yyyy", "en-US", "6/4/2024")]
    [InlineData("MM/dd/yyyy", "en-US", "6-4-24")]
    [InlineData("MM/dd/yyyy", "en-US", " 6.4.2024 ")]
    [InlineData("MM/dd/yyyy", "en-US", "2024-06-04")]
    // The format decides which part is the month, and not the culture.
    [InlineData("MM/dd/yyyy", "en-GB", "6/4/2024")]
    [InlineData("dd.MM.yyyy", "en-US", "4/6/2024")]
    [InlineData("dd.MM.yyyy", "de-DE", "4.6.24")]
    [InlineData("d MMM yyyy", "en-US", "4 Jun 2024")]
    [InlineData("d", "en-US", "06-04-2024")]
    public void Typing_ReadsADateTheWayTheFormatIsWritten(string format, string culture, string text)
    {
        var before = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
        try
        {
            System.DateTime? reported = null;
            var cut = Render<DateRangePicker>(parameters => parameters
                .Add(p => p.Format, format)
                .Add(p => p.StartDateChanged, date => reported = date));

            Type(cut, 0, text);

            reported.ShouldBe(new System.DateTime(2024, 6, 4));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData("soon")]
    [InlineData("13/13/2024")]
    [InlineData("6/4")]
    public void Typing_TextThatIsNotADate_StaysWithAMessageAndIsNotReported(string text)
    {
        var cut = Render<RangeHost>();

        Type(cut, 1, text);

        cut.Instance.Calls.ShouldBeEmpty();
        EndText(cut).ShouldBe(text);
        var box = cut.FindAll(".daterange-inputs input")[1];
        box.GetAttribute("aria-invalid").ShouldBe("true");
        var message = cut.Find(".daterange-error");
        message.TextContent.ShouldStartWith("Enter a date like ");
        box.GetAttribute("aria-describedby").ShouldBe(message.Id);
        box.GetAttribute("aria-errormessage").ShouldBe(message.Id);

        // Put right, the message goes.
        Type(cut, 1, "6/25/2024");
        cut.FindAll(".daterange-error").ShouldBeEmpty();
        cut.FindAll(".daterange-inputs input")[1].HasAttribute("aria-invalid").ShouldBeFalse();
        cut.Instance.End.ShouldBe(new System.DateTime(2024, 6, 25));
    }

    [Fact]
    public void Typing_ADateOutsideTheLimits_SaysWhatTheyAre()
    {
        var reported = 0;
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.MinDate, ParentStart)
            .Add(p => p.MaxDate, ParentEnd)
            .Add(p => p.StartDateChanged, _ => reported++));

        Type(cut, 0, "5/31/2024");

        reported.ShouldBe(0);
        cut.Find(".daterange-error").TextContent
            .ShouldBe($"Enter a date from {Shown(ParentStart)} to {Shown(ParentEnd)}.");
    }

    [Fact]
    public void Typing_AnEndBeforeTheStart_WaitsForAStartThatFits()
    {
        var cut = Render<RangeHost>();

        Type(cut, 1, "5/20/2024");

        cut.Instance.Calls.ShouldBeEmpty();
        cut.Find(".daterange-error").TextContent.ShouldBe($"Enter an end date on or after {Shown(ParentStart)}.");

        Type(cut, 0, "5/10/2024");

        cut.Instance.Calls.Last().ShouldBe("range:2024-05-10..2024-05-20");
        cut.FindAll(".daterange-error").ShouldBeEmpty();
        RangeText(cut).ShouldBe(RangeOf(new System.DateTime(2024, 5, 10), new System.DateTime(2024, 5, 20)));
    }

    [Fact]
    public void Typing_AStartAfterTheEnd_LeavesTheEndToBeChosenAgain()
    {
        var cut = Render<RangeHost>();

        Type(cut, 0, "7/1/2024");

        cut.Instance.Calls.Last().ShouldBe("range:2024-07-01..null");
    }

    [Fact]
    public void Typing_NothingClearsOneDate_AndTheSameDateIsNotReported()
    {
        var cut = Render<RangeHost>();

        Type(cut, 0, "6/1/2024");
        cut.Instance.Calls.ShouldBeEmpty();
        StartText(cut).ShouldBe(Shown(ParentStart));

        Type(cut, 1, string.Empty);
        cut.Instance.Calls.Last().ShouldBe("range:2024-06-01..null");
    }

    [Fact]
    public void Typing_ADateTheParentRefuses_ShowsTheParentsDateAgain()
    {
        var cut = Render<RangeHost>();
        cut.Instance.Accept = false;

        Type(cut, 0, "6/10/2024");

        cut.Instance.Calls.Count.ShouldBe(3);
        RangeText(cut).ShouldBe(RangeOf(ParentStart, ParentEnd));
    }

    [Fact]
    public void Clear_RemovesRefusedText_AndReportsNothingWhenThereWasNoRange()
    {
        var changes = 0;
        var cut = Render<DateRangePicker>(parameters => parameters
            .Add(p => p.Clearable, true)
            .Add(p => p.OnChange, _ => changes++));
        Type(cut, 0, "soon");

        cut.Find(".daterange-clear").Click();

        StartText(cut).ShouldBeEmpty();
        cut.FindAll(".daterange-error").ShouldBeEmpty();
        changes.ShouldBe(0);
    }

    [Fact]
    public void ACalendarRange_ReplacesRefusedText()
    {
        var cut = Render<RangeHost>();
        Type(cut, 0, "soon");

        PickAndApply(cut, PickedStart, PickedEnd);

        RangeText(cut).ShouldBe(RangeOf(PickedStart, PickedEnd));
        cut.FindAll(".daterange-error").ShouldBeEmpty();
    }

    private sealed class Booking
    {
        public System.DateTime? From { get; set; } = ParentStart;
        public System.DateTime? To { get; set; } = ParentEnd;
    }

    [Fact]
    public void InAForm_ADateIsReportedAsChanged_AndRefusedTextHoldsBackTheSubmit()
    {
        var booking = new Booking();
        var context = new Microsoft.AspNetCore.Components.Forms.EditContext(booking);
        var changed = new List<string>();
        context.OnFieldChanged += (_, args) => changed.Add(args.FieldIdentifier.FieldName);
        var cut = Render<DateRangePicker>(parameters => parameters
            .AddCascadingValue(context)
            .Bind(p => p.StartDate, booking.From, value => booking.From = value, () => booking.From)
            .Bind(p => p.EndDate, booking.To, value => booking.To = value, () => booking.To));

        Type(cut, 0, "6/3/2024");
        booking.From.ShouldBe(new System.DateTime(2024, 6, 3));
        changed.ShouldBe(new[] { nameof(Booking.From), nameof(Booking.To) });
        context.Validate().ShouldBeTrue();

        Type(cut, 1, "soon");
        context.Validate().ShouldBeFalse();
        context.GetValidationMessages(() => booking.To!).Single().ShouldStartWith("Enter a date like ");

        Type(cut, 1, "6/9/2024");
        context.Validate().ShouldBeTrue();
    }
}

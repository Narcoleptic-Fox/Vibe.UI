using Microsoft.AspNetCore.Components.Web.Virtualization;

namespace Vibe.UI.Tests.Components.Inputs;

public class MultiSelectTests : TestBase
{
    [Fact]
    public void MultiSelect_Renders_WithDefaultProps()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2", "Option 3" }));

        // Assert
        var multiselect = cut.Find(".multiselect-container");
        multiselect.ShouldNotBeNull();
    }

    [Fact]
    public void MultiSelect_Renders_Label()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Label, "Select items")
            .Add(p => p.Items, new List<string> { "Option 1" }));

        // Assert
        var label = cut.Find(".multiselect-label");
        label.TextContent.ShouldBe("Select items");
    }

    [Fact]
    public void MultiSelect_Shows_Placeholder_WhenNoSelection()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Placeholder, "Choose options...")
            .Add(p => p.Items, new List<string> { "Option 1" }));

        // Assert
        var input = cut.Find(".multiselect-input");
        input.GetAttribute("placeholder").ShouldBe("Choose options...");
        cut.FindAll(".multiselect-placeholder").ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_Renders_SearchInput()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1" }));

        // Assert
        var input = cut.Find(".multiselect-input");
        input.ShouldNotBeNull();
    }

    [Fact]
    public void MultiSelect_Applies_DisabledState()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1" })
            .Add(p => p.Disabled, true));

        // Assert
        var input = cut.Find(".multiselect-input");
        input.HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact]
    public void MultiSelect_Renders_Chevron()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1" }));

        // Assert
        var chevron = cut.Find(".multiselect-chevron");
        chevron.ShouldNotBeNull();
    }

    [Fact]
    public void MultiSelect_Opens_Dropdown_OnClick()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" }));

        var container = cut.Find(".multiselect-container");
        container.Click();

        // Assert
        cut.FindAll(".multiselect-dropdown").ShouldNotBeEmpty();
    }

    [Fact]
    public void MultiSelect_Renders_Options_InDropdown()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2", "Option 3" }));

        var container = cut.Find(".multiselect-container");
        container.Click();

        // Assert
        var options = cut.FindAll(".multiselect-option");
        options.Count.ShouldBeGreaterThanOrEqualTo(3);
    }

    [Fact]
    public void MultiSelect_Shows_Checkboxes_ForOptions()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1" }));

        var container = cut.Find(".multiselect-container");
        container.Click();

        // Assert
        cut.FindAll(".multiselect-checkbox").ShouldNotBeEmpty();
    }

    [Fact]
    public void MultiSelect_Renders_Indicators()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1" })
            .Add(p => p.AllowClear, true));

        // Assert - Check indicators container exists
        var indicators = cut.Find(".multiselect-indicators");
        indicators.ShouldNotBeNull();
    }

    [Fact]
    public void MultiSelect_EmptySelection_ShowsPlaceholder()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.SelectedItems, new List<string>())
            .Add(p => p.Placeholder, "Select items..."));

        // Assert
        var input = cut.Find(".multiselect-input");
        input.GetAttribute("placeholder").ShouldBe("Select items...");
        cut.FindAll(".multiselect-placeholder").ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_SingleSelection_ShowsTag()
    {
        // Act
        var selectedItems = new List<string> { "Option 1" };
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.SelectedItems, selectedItems));

        // Assert
        var tags = cut.FindAll(".multiselect-tag");
        tags.Count.ShouldBe(1);
        tags[0].TextContent.ShouldContain("Option 1");
    }

    [Fact]
    public void MultiSelect_MultipleSelections_ShowsMultipleTags()
    {
        // Act
        var selectedItems = new List<string> { "Option 1", "Option 2", "Option 3" };
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2", "Option 3" })
            .Add(p => p.SelectedItems, selectedItems));

        // Assert
        var tags = cut.FindAll(".multiselect-tag");
        tags.Count.ShouldBe(3);
    }

    [Fact]
    public void MultiSelect_ToggleItem_AddsToSelection()
    {
        // Arrange
        var selectedItems = new List<string>();
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.SelectedItems, selectedItems)
            .Add(p => p.SelectedItemsChanged, items => selectedItems = items));

        // Act - Open dropdown and click first option
        cut.Find(".multiselect-container").Click();
        var options = cut.FindAll(".multiselect-option");
        options[0].Click();

        // Assert
        selectedItems.Count.ShouldBe(1);
        selectedItems[0].ShouldBe("Option 1");
    }

    [Fact]
    public void MultiSelect_ToggleItem_RemovesFromSelection()
    {
        // Arrange
        var selectedItems = new List<string> { "Option 1" };
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.SelectedItems, selectedItems)
            .Add(p => p.SelectedItemsChanged, items => selectedItems = items));

        // Act - Open dropdown and click selected option to deselect
        cut.Find(".multiselect-container").Click();
        var options = cut.FindAll(".multiselect-option");
        options[0].Click();

        // Assert
        selectedItems.ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_MaxSelectedItems_PreventsFurtherSelection()
    {
        // Arrange
        var selectedItems = new List<string> { "Option 1", "Option 2" };
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2", "Option 3" })
            .Add(p => p.SelectedItems, selectedItems)
            .Add(p => p.MaxSelectedItems, 2)
            .Add(p => p.SelectedItemsChanged, items => selectedItems = items));

        // Act - Try to select a third item
        cut.Find(".multiselect-container").Click();
        var options = cut.FindAll(".multiselect-option");
        options[2].Click(); // Try to select Option 3

        // Assert - Should still have only 2 items
        selectedItems.Count.ShouldBe(2);
    }

    [Fact]
    public void MultiSelect_RemoveTag_UpdatesSelection()
    {
        // Arrange
        var selectedItems = new List<string> { "Option 1", "Option 2" };
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.SelectedItems, selectedItems)
            .Add(p => p.SelectedItemsChanged, items => selectedItems = items));

        // Act - Click remove button on first tag
        var removeButtons = cut.FindAll(".multiselect-tag-remove");
        removeButtons[0].Click();

        // Assert
        selectedItems.Count.ShouldBe(1);
        selectedItems[0].ShouldBe("Option 2");
    }

    [Fact]
    public void MultiSelect_HelperText_Displays()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1" })
            .Add(p => p.HelperText, "Select one or more options"));

        // Assert
        var helperText = cut.Find(".multiselect-helper-text");
        helperText.TextContent.ShouldBe("Select one or more options");
    }

    [Fact]
    public void MultiSelect_NoOptionsAvailable_ShowsMessage()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string>()));

        // Act - Open dropdown
        cut.Find(".multiselect-container").Click();

        // Assert
        var noOptions = cut.Find(".multiselect-no-options");
        noOptions.TextContent.ShouldBe("No options available");
    }

    [Fact]
    public void MultiSelect_SelectedOption_HasSelectedClass()
    {
        // Arrange
        var selectedItems = new List<string> { "Option 1" };
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.SelectedItems, selectedItems));

        // Act - Open dropdown
        cut.Find(".multiselect-container").Click();

        // Assert
        var options = cut.FindAll(".multiselect-option");
        options[0].ClassList.ShouldContain("selected");
        options[1].ClassList.ShouldNotContain("selected");
    }

    [Fact]
    public void MultiSelect_SelectedOption_ShowsCheckmark()
    {
        // Arrange
        var selectedItems = new List<string> { "Option 1" };
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.SelectedItems, selectedItems));

        // Act - Open dropdown
        cut.Find(".multiselect-container").Click();

        // Assert
        var checkboxes = cut.FindAll(".multiselect-checkbox");
        checkboxes[0].InnerHtml.ShouldContain("svg"); // First option has checkmark
    }

    private const string DomModule = "./_content/Vibe.UI/js/vibe-dom.js";

    private static List<string> ManyOptions(int count) =>
        Enumerable.Range(1, count).Select(i => $"Option {i}").ToList();

    // bUnit has no layout: its Virtualize draws the first options and never scrolls. What a browser
    // draws, and that a far option arrives when it is moved to, is covered by MultiSelectDocsTests.
    [Theory]
    [InlineData(50, false)]
    [InlineData(51, true)]
    [InlineData(300, true)]
    public void MultiSelect_VirtualizesOnlyLongLists(int count, bool virtualized)
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, ManyOptions(count)));
        cut.Find(".multiselect-container").Click();

        // Assert
        cut.HasComponent<Virtualize<(string Item, int Index)>>().ShouldBe(virtualized);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(300)]
    public void MultiSelect_Options_StateTheirPositionInTheWholeList(int count)
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, ManyOptions(count)));
        cut.Find(".multiselect-container").Click();

        // Assert
        var third = cut.FindAll("[role='option']")[2];
        third.TextContent.Trim().ShouldBe("Option 3");
        third.GetAttribute("aria-posinset").ShouldBe("3");
        third.GetAttribute("aria-setsize").ShouldBe(count.ToString());
    }

    [Fact]
    public void MultiSelect_ArrowKeys_ScrollTheListToTheHighlightedOption()
    {
        // Arrange
        var module = JSInterop.SetupModule(DomModule);
        module.Mode = JSRuntimeMode.Loose;
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, ManyOptions(300)));
        cut.Find(".multiselect-container").Click();

        // Act - Up from no highlight goes to the last option, which a browser has not drawn yet
        cut.Find(".multiselect-input").KeyDown("ArrowUp");

        // Assert
        var active = cut.Find(".multiselect-input").GetAttribute("aria-activedescendant");
        active.ShouldNotBeNull().ShouldEndWith("-option-299");
        var reveal = module.VerifyInvoke("revealListOption");
        reveal.Arguments[1].ShouldBe(cut.Find("[role='listbox']").Id);
        reveal.Arguments[2].ShouldBe(active);
        reveal.Arguments[3].ShouldBe(299);
        reveal.Arguments[4].ShouldBe(300);

        // Act - Down from the last option wraps to the first
        cut.Find(".multiselect-input").KeyDown("ArrowDown");

        // Assert
        cut.Find(".multiselect-option.highlighted").TextContent.Trim().ShouldBe("Option 1");
        module.VerifyInvoke("revealListOption", 2)[1].Arguments[3].ShouldBe(0);
    }

    [Fact]
    public void MultiSelect_Hover_HighlightsWithoutScrolling()
    {
        // Arrange
        var module = JSInterop.SetupModule(DomModule);
        module.Mode = JSRuntimeMode.Loose;
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, ManyOptions(300)));
        cut.Find(".multiselect-container").Click();

        // Act
        cut.FindAll(".multiselect-option")[4].MouseOver();

        // Assert
        cut.Find(".multiselect-option.highlighted").TextContent.Trim().ShouldBe("Option 5");
        module.VerifyNotInvoke("revealListOption");
    }

    [Fact]
    public void MultiSelect_Reopening_ScrollsBackToTheHighlightedOption()
    {
        // Arrange
        var module = JSInterop.SetupModule(DomModule);
        module.Mode = JSRuntimeMode.Loose;
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, ManyOptions(300)));
        cut.Find(".multiselect-container").Click();
        cut.Find(".multiselect-input").KeyDown("ArrowUp");

        // Act - Escape closes the list and the arrow key only opens it again
        cut.Find(".multiselect-input").KeyDown("Escape");
        cut.Find(".multiselect-input").KeyDown("ArrowDown");

        // Assert
        module.VerifyInvoke("revealListOption", 2)[1].Arguments[3].ShouldBe(299);
    }

    [Fact]
    public void MultiSelect_Searching_DropsTheHighlightAndReturnsToTheTop()
    {
        // Arrange - the highlight is on a position that also exists among the matches
        List<string>? reported = null;
        var module = JSInterop.SetupModule(DomModule);
        module.Mode = JSRuntimeMode.Loose;
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, ManyOptions(300))
            .Add(p => p.SelectedItemsChanged, items => reported = items));
        cut.Find(".multiselect-container").Click();
        cut.Find(".multiselect-input").KeyDown("ArrowDown");

        // Act
        cut.Find(".multiselect-input").Input("25");
        cut.Find(".multiselect-input").KeyDown("Enter");

        // Assert - Enter does not pick an option the user never moved to
        reported.ShouldBeNull();
        cut.FindAll(".multiselect-option.highlighted").ShouldBeEmpty();
        cut.Find(".multiselect-input").HasAttribute("aria-activedescendant").ShouldBeFalse();
        module.VerifyInvoke("setScrollPosition");

        // Act
        cut.Find(".multiselect-input").KeyDown("ArrowDown");
        cut.Find(".multiselect-input").KeyDown("Enter");

        // Assert
        reported.ShouldBe(new List<string> { "Option 25" });
    }

    [Fact]
    public void MultiSelect_Disabled_NoDropdownInteraction()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.Disabled, true));

        cut.Find(".multiselect-container").Click();

        // Assert - Dropdown should not open
        cut.FindAll(".multiselect-dropdown").ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_GeneratesUniqueId()
    {
        // Act
        var cut1 = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1" }));
        var cut2 = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1" }));

        // Assert - Each instance should have unique ID
        cut1.Instance.Id.ShouldNotBe(cut2.Instance.Id);
    }

    [Fact]
    public void MultiSelect_ForwardsClassAndAdditionalAttributes_ToRoot()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Class, "people-picker")
            .Add(p => p.Items, new List<string> { "Option 1" })
            .Add(p => p.AdditionalAttributes, new Dictionary<string, object>
            {
                { "data-testid", "multi" }
            }));

        // Assert
        var root = cut.Find(".vibe-multiselect");
        root.ClassList.ShouldContain("people-picker");
        root.GetAttribute("data-testid")!.ShouldBe("multi");
    }

    [Fact]
    public void MultiSelect_ExposesComboboxAndListboxSemantics()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Id, "skills")
            .Add(p => p.Label, "Skills")
            .Add(p => p.HelperText, "Choose one or more skills")
            .Add(p => p.Items, new List<string> { "C#", "F#" })
            .Add(p => p.SelectedItems, new List<string> { "C#" }));

        var input = cut.Find("input[role='combobox']");
        input.GetAttribute("id")!.ShouldBe("skills");
        input.GetAttribute("aria-expanded")!.ShouldBe("false");
        input.GetAttribute("aria-describedby").ShouldNotBeNullOrEmpty();
        cut.Find("label").GetAttribute("for")!.ShouldBe("skills");
        cut.Find(".multiselect-helper-text").GetAttribute("id")!.ShouldBe(input.GetAttribute("aria-describedby"));

        // Act
        cut.Find(".multiselect-container").Click();

        // Assert
        input = cut.Find("input[role='combobox']");
        input.GetAttribute("aria-expanded")!.ShouldBe("true");
        cut.Find("[role='listbox']").GetAttribute("aria-multiselectable")!.ShouldBe("true");

        var options = cut.FindAll("[role='option']");
        options.Count.ShouldBe(2);
        options[0].GetAttribute("aria-selected")!.ShouldBe("true");
        options[1].GetAttribute("aria-selected")!.ShouldBe("false");
    }

    [Fact]
    public void MultiSelect_ToggleItem_DoesNotMutateCallerOwnedSelectionList()
    {
        // Arrange
        var originalSelection = new List<string> { "Option 1" };
        List<string>? callbackSelection = null;
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.SelectedItems, originalSelection)
            .Add(p => p.SelectedItemsChanged, items => callbackSelection = items));

        // Act
        cut.Find(".multiselect-container").Click();
        cut.FindAll(".multiselect-option")[1].Click();

        // Assert
        originalSelection.ShouldBe(new List<string> { "Option 1" });
        callbackSelection.ShouldNotBeNull();
        callbackSelection.ShouldBe(new List<string> { "Option 1", "Option 2" });
        callbackSelection.ShouldNotBeSameAs(originalSelection);
    }

    [Fact]
    public void MultiSelect_KeyboardNavigation_HighlightsAndSelectsOption()
    {
        // Arrange
        List<string>? selectedItems = null;
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, new List<string> { "Option 1", "Option 2" })
            .Add(p => p.SelectedItemsChanged, items => selectedItems = items));

        var input = cut.Find(".multiselect-input");

        // Act
        input.KeyDown("ArrowDown");
        input.KeyDown("ArrowDown");

        // Assert
        cut.Find(".multiselect-option.highlighted").TextContent.ShouldContain("Option 1");
        cut.Find(".multiselect-input").GetAttribute("aria-activedescendant").ShouldNotBeNullOrEmpty();

        // Act
        input.KeyDown("Enter");

        // Assert
        selectedItems.ShouldBe(new List<string> { "Option 1" });
    }

    [Fact]
    public void MultiSelect_WithNullCollections_RendersEmptyDropdown()
    {
        // Act
        var cut = Render<MultiSelect<string>>(parameters => parameters
            .Add(p => p.Items, null!)
            .Add(p => p.SelectedItems, null!));

        cut.Find(".multiselect-container").Click();

        // Assert
        cut.Find(".multiselect-no-options").TextContent.ShouldBe("No options available");
    }

    private enum Shade
    {
        Light,
        Medium,
        Dark
    }

    // Ids and labels share no characters, so a match can only have come from one of them.
    private static readonly Dictionary<int, string> LabelsById = new()
    {
        [10] = "Alpha",
        [20] = "Beta",
        [30] = "Gamma"
    };

    private static string LabelFor(int id) => LabelsById.TryGetValue(id, out var label) ? label : string.Empty;

    [Fact]
    public void MultiSelect_DefaultFilter_MatchesTheLabel_NotTheUnderlyingValue()
    {
        // Arrange
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.ItemTemplate, LabelFor));

        cut.Find(".multiselect-container").Click();

        // Act - search by part of a label
        cut.Find(".multiselect-input").Input("alp");

        // Assert
        var options = cut.FindAll(".multiselect-option");
        options.Count.ShouldBe(1);
        options[0].TextContent.Trim().ShouldBe("Alpha");

        // Act - search by the id behind that label
        cut.Find(".multiselect-input").Input("10");

        // Assert
        cut.FindAll(".multiselect-option").ShouldBeEmpty();
        cut.Find(".multiselect-no-options").ShouldNotBeNull();
    }

    [Fact]
    public void MultiSelect_FilterFunc_WinsOverTheLabelFilter()
    {
        // Arrange - a filter that matches the id, which the label filter would not
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.ItemTemplate, LabelFor)
            .Add(p => p.FilterFunc, (id, search) => id.ToString() == search));

        cut.Find(".multiselect-container").Click();

        // Act
        cut.Find(".multiselect-input").Input("20");

        // Assert
        var options = cut.FindAll(".multiselect-option");
        options.Count.ShouldBe(1);
        options[0].TextContent.Trim().ShouldBe("Beta");

        // Act - a label the supplied filter does not look at
        cut.Find(".multiselect-input").Input("Beta");

        // Assert
        cut.FindAll(".multiselect-option").ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_EnumItems_SelectAndReportTheEnumValue()
    {
        // Arrange
        List<Shade>? reported = null;
        var cut = Render<MultiSelect<Shade>>(parameters => parameters
            .Add(p => p.Items, Enum.GetValues<Shade>())
            .Add(p => p.ItemTemplate, shade => $"{shade} tone")
            .Add(p => p.SelectedItemsChanged, items => reported = items));

        cut.Find(".multiselect-container").Click();

        // Act - pick the last value, so default(Shade) cannot pass for it
        cut.FindAll(".multiselect-option")[2].Click();

        // Assert
        reported.ShouldBe(new List<Shade> { Shade.Dark });
        var tags = cut.FindAll(".multiselect-tag-label");
        tags.Count.ShouldBe(1);
        tags[0].TextContent.ShouldBe("Dark tone");
    }

    [Fact]
    public void MultiSelect_EmptySelectionOfValueType_ShowsPlaceholderAndNoTag()
    {
        // Act - an empty list of ints must not surface default(int) as a selection
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.ItemTemplate, LabelFor)
            .Add(p => p.SelectedItems, new List<int>())
            .Add(p => p.Placeholder, "Any"));

        // Assert
        cut.FindAll(".multiselect-tag").ShouldBeEmpty();
        cut.Find(".multiselect-input").GetAttribute("placeholder").ShouldBe("Any");
    }

    [Fact]
    public void MultiSelect_ParentPassingEmptyList_ClearsTheTags()
    {
        // Arrange
        var changes = 0;
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.ItemTemplate, LabelFor)
            .Add(p => p.SelectedItems, new List<int> { 10, 30 })
            .Add(p => p.SelectedItemsChanged, _ => changes++)
            .Add(p => p.Placeholder, "Any"));

        cut.FindAll(".multiselect-tag").Count.ShouldBe(2);

        // Act - the parent resets the selection
        cut.Render(parameters => parameters
            .Add(p => p.SelectedItems, new List<int>()));

        // Assert
        cut.FindAll(".multiselect-tag").ShouldBeEmpty();
        cut.Find(".multiselect-input").GetAttribute("placeholder").ShouldBe("Any");
        changes.ShouldBe(0);
    }

    [Fact]
    public void MultiSelect_TagWithNoLabel_StillNamesItsRemoveButton()
    {
        // Act - 99 has no label, so the tag text is empty
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.ItemTemplate, LabelFor)
            .Add(p => p.SelectedItems, new List<int> { 10, 99 }));

        // Assert
        var removeButtons = cut.FindAll(".multiselect-tag-remove");
        removeButtons.Count.ShouldBe(2);
        removeButtons[0].GetAttribute("aria-label").ShouldBe("Remove Alpha");
        removeButtons[1].GetAttribute("aria-label").ShouldBe("Remove item");
    }

    [Fact]
    public void MultiSelect_TypingIntoAClosedList_OpensIt()
    {
        // Arrange
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.ItemTemplate, LabelFor));
        cut.FindAll(".multiselect-dropdown").ShouldBeEmpty();

        // Act
        cut.Find(".multiselect-input").Input("be");

        // Assert
        var options = cut.FindAll(".multiselect-option");
        options.Count.ShouldBe(1);
        options[0].TextContent.Trim().ShouldBe("Beta");
    }

    private const string ClearSelectionButton = ".multiselect-clear-selection";

    private IRenderedComponent<MultiSelect<int>> RenderClearable(
        List<int> selected,
        Action<List<int>>? onChanged = null,
        bool disabled = false) =>
        Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.ItemTemplate, LabelFor)
            .Add(p => p.SelectedItems, selected)
            .Add(p => p.SelectedItemsChanged, items => onChanged?.Invoke(items))
            .Add(p => p.Placeholder, "Any")
            .Add(p => p.Disabled, disabled)
            .Add(p => p.Clearable, true));

    [Fact]
    public void MultiSelect_ClearSelectionButton_IsOffByDefault()
    {
        // Act
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.ItemTemplate, LabelFor)
            .Add(p => p.SelectedItems, new List<int> { 10 }));

        // Assert
        cut.FindAll(".multiselect-tag").Count.ShouldBe(1);
        cut.FindAll(ClearSelectionButton).ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_Clearable_ShowsTheButtonOnlyWhileSomethingIsSelected()
    {
        // Act
        var empty = RenderClearable(new List<int>());
        var selected = RenderClearable(new List<int> { 10 });

        // Assert
        empty.FindAll(ClearSelectionButton).ShouldBeEmpty();
        selected.Find(ClearSelectionButton).GetAttribute("aria-label").ShouldBe("Clear selection");
        selected.Find(ClearSelectionButton).GetAttribute("type").ShouldBe("button");
    }

    [Fact]
    public void MultiSelect_ClearSelection_ReportsOneEmptyListAndShowsThePlaceholder()
    {
        // Arrange
        var callerList = new List<int> { 10, 30 };
        var reported = new List<List<int>>();
        var cut = RenderClearable(callerList, reported.Add);

        // Act
        cut.Find(ClearSelectionButton).Click();

        // Assert
        reported.Count.ShouldBe(1);
        reported[0].ShouldBeEmpty();
        reported[0].ShouldNotBeSameAs(callerList);
        callerList.ShouldBe(new List<int> { 10, 30 });
        cut.FindAll(".multiselect-tag").ShouldBeEmpty();
        cut.FindAll(ClearSelectionButton).ShouldBeEmpty();
        cut.Find(".multiselect-input").GetAttribute("placeholder").ShouldBe("Any");
    }

    [Fact]
    public void MultiSelect_ClearSelection_DoesNotToggleTheDropdown()
    {
        // Arrange - the button sits inside the container, whose click opens the list
        var cut = RenderClearable(new List<int> { 10 });

        // Act
        cut.Find(ClearSelectionButton).Click();

        // Assert
        cut.FindAll(".multiselect-dropdown").ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_ClearSelection_DoesNothingWhenDisabled()
    {
        // Arrange
        var changes = 0;
        var cut = RenderClearable(new List<int> { 10 }, _ => changes++, disabled: true);

        // Act
        var button = cut.Find(ClearSelectionButton);
        button.HasAttribute("disabled").ShouldBeTrue();
        button.Click();

        // Assert
        changes.ShouldBe(0);
        cut.FindAll(".multiselect-tag").Count.ShouldBe(1);
    }

    [Fact]
    public void MultiSelect_ClearButton_ClearsTheSearchTextBeforeTheSelection()
    {
        // Arrange
        var changes = 0;
        var cut = RenderClearable(new List<int> { 10 }, _ => changes++);
        cut.Find(".multiselect-input").Input("gam");

        // Assert - one button, and it names the smaller action
        var buttons = cut.FindAll(".multiselect-clear");
        buttons.Count.ShouldBe(1);
        buttons[0].GetAttribute("aria-label").ShouldBe("Clear search");

        // Act
        buttons[0].Click();

        // Assert - the selection survived, and the same slot now offers to clear it
        changes.ShouldBe(0);
        cut.FindAll(".multiselect-tag").Count.ShouldBe(1);
        cut.Find(".multiselect-input").GetAttribute("value").ShouldBeNullOrEmpty();
        buttons = cut.FindAll(".multiselect-clear");
        buttons.Count.ShouldBe(1);
        buttons[0].GetAttribute("aria-label").ShouldBe("Clear selection");
    }

    [Fact]
    public void MultiSelect_ClearSelection_ReturnsFocusToTheInputWithoutOpeningTheList()
    {
        // Arrange
        var cut = RenderClearable(new List<int> { 10 });

        // Act
        cut.Find(ClearSelectionButton).Click();

        // Assert - the button is gone, so focus is sent to the input
        JSInterop.VerifyFocusAsyncInvoke();

        // Act - the focus event that move produces in a browser
        cut.Find(".multiselect-input").Focus();

        // Assert
        cut.FindAll(".multiselect-dropdown").ShouldBeEmpty();

        // Act - a later focus is the user's own and opens the list as usual
        cut.Find(".multiselect-input").Blur();
        cut.Find(".multiselect-input").Focus();

        // Assert
        cut.FindAll(".multiselect-dropdown").Count.ShouldBe(1);
    }

    [Fact]
    public void MultiSelect_ClearSelection_DoesNotSwallowALaterFocusWhenNoneFollowedTheClear()
    {
        // Arrange - the input already had focus, so the clear produces no focus event
        var cut = RenderClearable(new List<int> { 10 });
        cut.Find(ClearSelectionButton).Click();

        // Act
        cut.Find(".multiselect-input").Blur();
        cut.Find(".multiselect-input").Focus();

        // Assert
        cut.FindAll(".multiselect-dropdown").Count.ShouldBe(1);
    }

    [Fact]
    public void MultiSelect_Size_DefaultsToMedium()
    {
        // Act
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList()));

        // Assert
        var root = cut.Find(".vibe-multiselect");
        root.ClassList.ShouldContain("vibe-multiselect-medium");
        root.ClassList.ShouldNotContain("vibe-multiselect-small");
        root.ClassList.ShouldNotContain("vibe-multiselect-large");
    }

    [Theory]
    [InlineData(ComponentSize.Small, "vibe-multiselect-small")]
    [InlineData(ComponentSize.Medium, "vibe-multiselect-medium")]
    [InlineData(ComponentSize.Large, "vibe-multiselect-large")]
    public void MultiSelect_Size_AddsItsClassToTheRoot(ComponentSize size, string expectedClass)
    {
        // Act
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.Class, "filter")
            .Add(p => p.Size, size));

        // Assert
        var root = cut.Find(".vibe-multiselect");
        root.ClassList.ShouldContain(expectedClass);
        root.ClassList.ShouldContain("filter");
        root.ClassList.Count(name => name.StartsWith("vibe-multiselect-")).ShouldBe(1);
    }

    [Fact]
    public void MultiSelect_Size_UndefinedValueFallsBackToMedium()
    {
        // Act
        var cut = Render<MultiSelect<int>>(parameters => parameters
            .Add(p => p.Items, LabelsById.Keys.ToList())
            .Add(p => p.Size, (ComponentSize)999));

        // Assert
        var root = cut.Find(".vibe-multiselect");
        root.ClassList.ShouldContain("vibe-multiselect-medium");
        root.ClassList.ShouldNotContain("vibe-multiselect-999");
    }

    [Fact]
    public void MultiSelect_FocusLeavingTheInput_ClosesTheList()
    {
        // Arrange
        var cut = RenderClearable(new List<int>());
        cut.Find(".multiselect-input").Focus();
        cut.FindAll(".multiselect-dropdown").Count.ShouldBe(1);

        // Act - Tab away, or a press somewhere else on the page
        cut.Find(".multiselect-input").Blur();

        // Assert
        cut.FindAll(".multiselect-dropdown").ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_PressesInsideTheControl_DoNotTakeFocusFromTheInput()
    {
        // Arrange - the list closes on blur, so a press on an option, a tag or the chevron must
        // not blur the input before its click arrives. A press on the input itself must still
        // focus it, so it is kept out of the box's rule.
        var cut = RenderClearable(new List<int> { 10 });
        cut.Find(".multiselect-container").Click();

        // Assert
        cut.Find(".multiselect-container").HasAttribute("blazor:onmousedown:preventdefault").ShouldBeTrue();
        cut.Find(".multiselect-dropdown").HasAttribute("blazor:onmousedown:preventdefault").ShouldBeTrue();
        cut.Find(".multiselect-input").HasAttribute("blazor:onmousedown:stoppropagation").ShouldBeTrue();
        cut.FindAll(".multiselect-backdrop").ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_OpeningFromTheBox_MovesFocusToTheInput()
    {
        // Arrange
        var cut = RenderClearable(new List<int>());

        // Act - a click on the box, not on the input
        cut.Find(".multiselect-container").Click();

        // Assert - the list is open and focus is sent to the input, so leaving it closes the list
        cut.FindAll(".multiselect-dropdown").Count.ShouldBe(1);
        JSInterop.VerifyFocusAsyncInvoke();

        // Act - the focus event that move produces must not toggle anything
        cut.Find(".multiselect-input").Focus();

        // Assert
        cut.FindAll(".multiselect-dropdown").Count.ShouldBe(1);

        // Act
        cut.Find(".multiselect-input").Blur();

        // Assert
        cut.FindAll(".multiselect-dropdown").ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_ClickingTheFocusedInput_OpensAClosedList()
    {
        // Arrange - focused, then closed with Escape: no focus event will come to reopen it
        var cut = RenderClearable(new List<int>());
        cut.Find(".multiselect-input").Focus();
        cut.Find(".multiselect-input").KeyDown("Escape");
        cut.FindAll(".multiselect-dropdown").ShouldBeEmpty();

        // Act
        cut.Find(".multiselect-input").Click();

        // Assert
        cut.FindAll(".multiselect-dropdown").Count.ShouldBe(1);
    }

    [Fact]
    public void MultiSelect_PickingAnOption_KeepsTheListOpen()
    {
        // Arrange
        var reported = new List<List<int>>();
        var cut = RenderClearable(new List<int>(), reported.Add);
        cut.Find(".multiselect-input").Focus();

        // Act
        cut.FindAll(".multiselect-option")[1].Click();

        // Assert
        reported.Count.ShouldBe(1);
        reported[0].ShouldBe(new List<int> { 20 });
        cut.FindAll(".multiselect-dropdown").Count.ShouldBe(1);
    }

    [Fact]
    public void MultiSelect_RemovingATag_ReturnsFocusToTheInputWithoutOpeningTheList()
    {
        // Arrange
        var cut = RenderClearable(new List<int> { 10, 30 });

        // Act
        cut.FindAll(".multiselect-tag-remove")[0].Click();

        // Assert - the tag's button is gone, so focus is sent to the input
        JSInterop.VerifyFocusAsyncInvoke();
        cut.FindAll(".multiselect-tag").Count.ShouldBe(1);

        // Act - the focus event that move produces in a browser
        cut.Find(".multiselect-input").Focus();

        // Assert
        cut.FindAll(".multiselect-dropdown").ShouldBeEmpty();
    }

    [Fact]
    public void MultiSelect_ClearingTheSearch_ReturnsFocusToTheInput()
    {
        // Arrange
        var cut = RenderClearable(new List<int> { 10 });
        cut.Find(".multiselect-input").Input("gam");

        // Act
        cut.Find(".multiselect-clear").Click();

        // Assert
        JSInterop.VerifyFocusAsyncInvoke();
        cut.Find(".multiselect-input").GetAttribute("value").ShouldBeNullOrEmpty();
    }
}

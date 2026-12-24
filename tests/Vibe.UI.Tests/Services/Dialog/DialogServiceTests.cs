using System.Reflection;
using Microsoft.AspNetCore.Components;
using Vibe.UI.Services.Dialog;

namespace Vibe.UI.Tests.Services.Dialog;

/// <summary>
/// B4.2: a dialog's answer is typed, and "dismissed" is not an answer. A dialog is ended through
/// the handle made for it, so an answer of the wrong type cannot be given and an old handle
/// cannot end a newer dialog.
/// </summary>
public class DialogServiceTests : TestBase
{
    public sealed record Reason(string Text);

    private IDialogService Dialogs => Services.GetRequiredService<IDialogService>();

    private IRenderedComponent<DialogContainer> container = default!;

    private void RenderContainer() => container = Render<DialogContainer>();

    // Every wait for a dialog to end has a limit. A dialog that never ends is the failure
    // these tests are most likely to meet, and without a limit it hangs the run instead of
    // failing it.
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    private static Task<T> Soon<T>(Task<T> ending) => ending.WaitAsync(Limit);

    private static Task Soon(Task ending) => ending.WaitAsync(Limit);

    // Inline content that keeps the handle it was given, so the test can end the dialog.
    private static RenderFragment<DialogHandle<T>> Capture<T>(Action<DialogHandle<T>> keep) =>
        dialog =>
        {
            keep(dialog);
            return builder => builder.AddContent(0, "Body");
        };

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public async Task A_number_given_as_the_answer_comes_back_as_that_number_and_as_an_answer(int answer)
    {
        RenderContainer();
        DialogHandle<int>? handle = null;
        var task = Dialogs.ShowAsync(string.Empty, Capture<int>(h => handle = h));

        handle!.Close(answer);
        DialogResult<int> result = await Soon(task);

        // Zero is an answer. It must not be read as "no answer".
        result.IsAnswered.ShouldBeTrue();
        result.IsDismissed.ShouldBeFalse();
        result.Value.ShouldBe(answer);
        result.TryGetValue(out int value).ShouldBeTrue();
        value.ShouldBe(answer);
    }

    [Fact]
    public async Task A_dismissed_dialog_has_no_answer_and_says_so()
    {
        RenderContainer();
        DialogHandle<int>? handle = null;
        var task = Dialogs.ShowAsync(string.Empty, Capture<int>(h => handle = h));

        handle!.Dismiss();
        DialogResult<int> result = await Soon(task);

        result.IsDismissed.ShouldBeTrue();
        result.IsAnswered.ShouldBeFalse();
        result.TryGetValue(out _).ShouldBeFalse();
        result.GetValueOrDefault(-1).ShouldBe(-1);
        Should.Throw<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public async Task False_is_an_answer_too()
    {
        RenderContainer();
        DialogHandle<bool>? handle = null;
        var task = Dialogs.ShowAsync(string.Empty, Capture<bool>(h => handle = h));

        handle!.Close(false);

        (await Soon(task)).IsAnswered.ShouldBeTrue();
        (await Soon(task)).Value.ShouldBeFalse();
    }

    [Fact]
    public async Task The_close_button_Escape_and_a_click_outside_dismiss()
    {
        RenderContainer();

        var byButton = Dialogs.ShowAsync<int>("Title", _ => builder => builder.AddContent(0, "Body"));
        container.WaitForElement(".vibe-dialog-close").Click();
        (await Soon(byButton)).IsDismissed.ShouldBeTrue();

        var byEscape = Dialogs.ShowAsync<int>("Title", _ => builder => builder.AddContent(0, "Body"));
        container.WaitForElement(".vibe-dialog-overlay");
        await container.InvokeAsync(container.Instance.HandleDialogEscape);
        (await Soon(byEscape)).IsDismissed.ShouldBeTrue();

        var byBackdrop = Dialogs.ShowAsync<int>("Title", _ => builder => builder.AddContent(0, "Body"));
        container.WaitForElement(".vibe-dialog-overlay").Click();
        (await Soon(byBackdrop)).IsDismissed.ShouldBeTrue();

        container.WaitForAssertion(() => container.FindAll(".vibe-dialog-host").ShouldBeEmpty());
    }

    [Fact]
    public async Task A_component_is_shown_with_its_parameters_and_gives_back_its_own_type()
    {
        RenderContainer();

        Task<DialogResult<Reason>> task = Dialogs.ShowAsync<ReasonDialog, Reason>(
            "Remove", new DialogParameters().Add(nameof(ReasonDialog.ItemName), "Part 7"));

        container.WaitForElement("[data-testid='reason-for']").TextContent.ShouldBe("Why remove Part 7?");
        container.Find("[data-testid='reason-give']").Click();

        DialogResult<Reason> result = await Soon(task);
        result.Value.ShouldBe(new Reason("Duplicate"));
        container.WaitForAssertion(() => container.FindAll(".vibe-dialog-host").ShouldBeEmpty());
    }

    [Fact]
    public async Task A_components_own_cancel_is_a_dismissal()
    {
        RenderContainer();
        var task = Dialogs.ShowAsync<ReasonDialog, Reason>("Remove");

        container.WaitForElement("[data-testid='reason-cancel']").Click();

        (await Soon(task)).IsDismissed.ShouldBeTrue();
    }

    [Fact]
    public async Task A_handle_from_an_earlier_dialog_does_not_end_a_later_one()
    {
        RenderContainer();
        DialogHandle<int>? first = null;
        var firstTask = Dialogs.ShowAsync("First", Capture<int>(h => first = h));
        first!.Dismiss();
        (await Soon(firstTask)).IsDismissed.ShouldBeTrue();

        DialogHandle<int>? second = null;
        var secondTask = Dialogs.ShowAsync("Second", Capture<int>(h => second = h));
        container.WaitForAssertion(() => container.Find(".vibe-dialog-title").TextContent.ShouldBe("Second"));

        // Something still holding the first dialog's handle uses it, every way it can.
        int closed = 0;
        Dialogs.OnDialogClosed += (_, _) => closed++;
        first.Close(1);
        first.Dismiss();

        secondTask.IsCompleted.ShouldBeFalse();
        container.Find(".vibe-dialog-title").TextContent.ShouldBe("Second");
        (await Soon(firstTask)).IsDismissed.ShouldBeTrue();

        // And the service still knows the second is showing: nothing was announced as closed,
        // and a third cannot open over it. A service that had lost track would let it.
        closed.ShouldBe(0);
        Should.Throw<InvalidOperationException>(() =>
            Dialogs.ShowAsync<int>("Third", _ => builder => builder.AddContent(0, "Body")));

        second!.Close(2);
        (await Soon(secondTask)).Value.ShouldBe(2);
        closed.ShouldBe(1);
    }

    [Fact]
    public async Task The_first_to_end_a_dialog_decides_how_it_ended()
    {
        RenderContainer();
        DialogHandle<int>? handle = null;
        var task = Dialogs.ShowAsync(string.Empty, Capture<int>(h => handle = h));
        int closed = 0;
        Dialogs.OnDialogClosed += (_, _) => closed++;

        handle!.Close(5);
        handle.Close(6);
        handle.Dismiss();
        Dialogs.Dismiss();

        (await Soon(task)).Value.ShouldBe(5);
        closed.ShouldBe(1);
    }

    [Fact]
    public async Task One_dialog_at_a_time_and_another_can_follow()
    {
        RenderContainer();
        DialogHandle<int>? handle = null;
        var first = Dialogs.ShowAsync("First", Capture<int>(h => handle = h));

        Should.Throw<InvalidOperationException>(() =>
            Dialogs.ShowAsync<int>("Second", _ => builder => builder.AddContent(0, "Body")))
            .Message.ShouldContain("already open");

        handle!.Close(1);
        await Soon(first);

        var next = Dialogs.ShowAsync("Third", Capture<int>(h => handle = h));
        handle.Close(3);
        (await Soon(next)).Value.ShouldBe(3);
    }

    [Fact]
    public void With_no_container_on_the_page_showing_a_dialog_says_so()
    {
        // Nothing would draw it and nothing could answer it: the task would never complete.
        var error = Should.Throw<InvalidOperationException>(() =>
            Dialogs.ShowAsync<int>("Lost", _ => builder => builder.AddContent(0, "Body")));

        error.Message.ShouldContain("DialogContainer");
    }

    [Fact]
    public async Task A_dialog_whose_container_goes_away_is_dismissed_and_another_can_open()
    {
        RenderContainer();
        var task = Dialogs.ShowAsync<int>("Open", _ => builder => builder.AddContent(0, "Body"));
        container.WaitForElement(".vibe-dialog-container");

        await container.InvokeAsync(() => container.Instance.Dispose());

        // Whoever opened it is not left waiting for an answer nobody can give.
        (await Soon(task)).IsDismissed.ShouldBeTrue();

        RenderContainer();
        DialogHandle<int>? handle = null;
        var next = Dialogs.ShowAsync("Next", Capture<int>(h => handle = h));
        handle!.Close(9);
        (await Soon(next)).Value.ShouldBe(9);
    }

    [Fact]
    public async Task Confirm_is_true_only_for_the_OK_button()
    {
        RenderContainer();

        var ok = Dialogs.ShowConfirmAsync("Delete?", "It cannot be undone.", "Delete", "Keep");
        container.WaitForElement(".vibe-dialog-button-primary").TextContent.ShouldBe("Delete");
        container.Find(".vibe-dialog-button-primary").Click();
        (await Soon(ok)).ShouldBeTrue();

        var cancel = Dialogs.ShowConfirmAsync("Delete?", "It cannot be undone.", "Delete", "Keep");
        container.WaitForElement(".vibe-dialog-button-secondary").Click();
        (await Soon(cancel)).ShouldBeFalse();

        var escape = Dialogs.ShowConfirmAsync("Delete?", "It cannot be undone.");
        container.WaitForElement(".vibe-dialog-overlay");
        await container.InvokeAsync(container.Instance.HandleDialogEscape);
        (await Soon(escape)).ShouldBeFalse();
    }

    [Fact]
    public async Task Prompt_gives_the_text_for_OK_even_when_empty_and_null_otherwise()
    {
        RenderContainer();

        var typed = Dialogs.ShowPromptAsync("Name", "What is it called?", "Part");
        container.WaitForElement(".vibe-dialog-input").Input("Part 7");
        container.Find(".vibe-dialog-button-primary").Click();
        (await Soon(typed)).ShouldBe("Part 7");

        // Cleared and confirmed is an answer: the empty text. It is not a cancel.
        var cleared = Dialogs.ShowPromptAsync("Name", "What is it called?", "Part");
        container.WaitForElement(".vibe-dialog-input").Input(string.Empty);
        container.Find(".vibe-dialog-button-primary").Click();
        (await Soon(cleared)).ShouldBe(string.Empty);

        var untouched = Dialogs.ShowPromptAsync("Name", "What is it called?", "Part");
        container.WaitForElement(".vibe-dialog-button-primary").Click();
        (await Soon(untouched)).ShouldBe("Part");

        var cancelled = Dialogs.ShowPromptAsync("Name", "What is it called?", "Part");
        container.WaitForElement(".vibe-dialog-button-secondary").Click();
        (await Soon(cancelled)).ShouldBeNull();

        var escaped = Dialogs.ShowPromptAsync("Name", "What is it called?", "Part");
        container.WaitForElement(".vibe-dialog-overlay");
        await container.InvokeAsync(container.Instance.HandleDialogEscape);
        (await Soon(escaped)).ShouldBeNull();
    }

    [Theory]
    [InlineData(DialogTone.Primary, "vibe-dialog-button-primary")]
    [InlineData(DialogTone.Warning, "vibe-dialog-button-warning")]
    [InlineData(DialogTone.Destructive, "vibe-dialog-button-destructive")]
    public async Task The_tone_colors_the_button_that_says_yes(DialogTone tone, string expected)
    {
        RenderContainer();

        var confirm = Dialogs.ShowConfirmAsync("Remove", "Remove it?", "Remove", "Keep", tone);
        container.WaitForElement(".vibe-dialog-actions");
        container.FindAll(".vibe-dialog-button").Select(button => button.TextContent).ShouldBe(["Keep", "Remove"]);
        container.FindAll(".vibe-dialog-button")[0].ClassList.ShouldContain("vibe-dialog-button-secondary");
        container.FindAll(".vibe-dialog-button")[1].ClassList.ShouldContain(expected);
        container.FindAll(".vibe-dialog-button")[1].Click();
        (await Soon(confirm)).ShouldBeTrue();

        var prompt = Dialogs.ShowPromptAsync("Remove", "Why?", tone: tone);
        container.WaitForElement(".vibe-dialog-input");
        container.Find($".{expected}").Click();
        (await Soon(prompt)).ShouldBe(string.Empty);
    }

    [Fact]
    public async Task A_required_prompt_waits_for_an_answer_and_trims_it()
    {
        RenderContainer();

        var reason = Dialogs.ShowPromptAsync("Cancel", "Why?", required: true);
        container.WaitForElement(".vibe-dialog-input").GetAttribute("aria-required").ShouldBe("true");
        container.Find(".vibe-dialog-button-primary").HasAttribute("disabled").ShouldBeTrue();

        // Spaces are not an answer, and Enter, which submits, does not get past the disabled button.
        container.Find(".vibe-dialog-input").Input("   ");
        container.Find(".vibe-dialog-button-primary").HasAttribute("disabled").ShouldBeTrue();
        container.Find("form.vibe-dialog-form").Submit();
        reason.IsCompleted.ShouldBeFalse();

        container.Find(".vibe-dialog-input").Input("  Out of stock ");
        container.Find(".vibe-dialog-button-primary").HasAttribute("disabled").ShouldBeFalse();
        container.Find(".vibe-dialog-button-primary").Click();
        (await Soon(reason)).ShouldBe("Out of stock");

        var cancelled = Dialogs.ShowPromptAsync("Cancel", "Why?", required: true);
        container.WaitForElement(".vibe-dialog-button-secondary").Click();
        (await Soon(cancelled)).ShouldBeNull();
    }

    [Fact]
    public async Task Enter_answers_a_prompt()
    {
        RenderContainer();

        var name = Dialogs.ShowPromptAsync("Name", "What is it called?");
        container.WaitForElement(".vibe-dialog-input").Input("Gasket");
        container.Find("form.vibe-dialog-form").Submit();
        (await Soon(name)).ShouldBe("Gasket");
    }

    [Fact]
    public async Task Alert_completes_however_it_is_closed()
    {
        RenderContainer();

        var byButton = Dialogs.ShowAlertAsync("Saved", "All done.", "Fine");
        container.WaitForElement(".vibe-dialog-button-primary").TextContent.ShouldBe("Fine");
        container.Find(".vibe-dialog-button-primary").Click();
        await Soon(byButton);

        var byEscape = Dialogs.ShowAlertAsync("Saved", "All done.");
        container.WaitForElement(".vibe-dialog-overlay");
        await container.InvokeAsync(container.Instance.HandleDialogEscape);
        await Soon(byEscape);
    }

    [Fact]
    public void Nothing_public_about_dialogs_passes_an_answer_as_object()
    {
        // The milestone's own words: no Task<object?> on the dialog API. Wider than that here:
        // no public member in the dialog namespace takes or gives a bare object, so an answer
        // has nowhere to lose its type. DialogParameters is the one exception and is named:
        // it carries a component's parameters by name, which is another matter.
        Type[] types = typeof(IDialogService).Assembly.GetExportedTypes()
            .Where(type => type.Namespace == typeof(IDialogService).Namespace && type != typeof(DialogParameters))
            .ToArray();
        types.Length.ShouldBeGreaterThanOrEqualTo(7);

        static bool IsBareObject(Type type) =>
            type == typeof(object)
            || (type.IsGenericType && type.GetGenericArguments().Any(IsBareObject));

        const BindingFlags Declared =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var offenders = new List<string>();
        foreach (Type type in types)
        {
            foreach (MethodInfo method in type.GetMethods(Declared))
            {
                // An event's handler takes the sender as object, by the framework's convention.
                if (method.IsSpecialName && (method.Name.StartsWith("add_") || method.Name.StartsWith("remove_")))
                {
                    continue;
                }

                if (IsBareObject(method.ReturnType) || method.GetParameters().Any(p => IsBareObject(p.ParameterType)))
                {
                    offenders.Add($"{type.Name}.{method.Name}");
                }
            }

            offenders.AddRange(type.GetProperties(Declared)
                .Where(property => IsBareObject(property.PropertyType))
                .Select(property => $"{type.Name}.{property.Name}"));
        }

        offenders.ShouldBeEmpty();
    }
}

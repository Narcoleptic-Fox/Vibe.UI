using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace Vibe.UI.Services.Dialog;

/// <summary>
/// What a prompt shows. A component and not a fragment, because its OK button follows the text
/// while it is typed, and a fragment has nothing to render it again.
/// </summary>
internal sealed class PromptContent : ComponentBase, IDialogContent<string>
{
    private readonly string inputId = "dialog-prompt-" + Guid.NewGuid().ToString("N");
    private string entered = string.Empty;

    [Parameter]
    public DialogHandle<string> Dialog { get; set; } = default!;

    [Parameter]
    public string Message { get; set; } = string.Empty;

    [Parameter]
    public string DefaultValue { get; set; } = string.Empty;

    [Parameter]
    public string OkText { get; set; } = string.Empty;

    [Parameter]
    public string CancelText { get; set; } = string.Empty;

    [Parameter]
    public bool Required { get; set; }

    [Parameter]
    public string OkClass { get; set; } = string.Empty;

    private bool CanAnswer => !Required || !string.IsNullOrWhiteSpace(entered);

    protected override void OnInitialized() => entered = DefaultValue;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "vibe-dialog-content");

        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "class", "vibe-dialog-message");
        builder.AddContent(4, Message);
        builder.CloseElement();

        // A form, so that Enter answers, as it does in a browser's own prompt. A key handler would
        // close the dialog on the key's way down, and the same press would then click the button
        // that opened it, which has the focus back.
        builder.OpenElement(5, "form");
        builder.AddAttribute(6, "class", "vibe-dialog-form");
        builder.AddAttribute(7, "onsubmit", EventCallback.Factory.Create<EventArgs>(this, Answer));
        builder.AddEventPreventDefaultAttribute(8, "onsubmit", true);
        builder.OpenElement(9, "input");
        builder.AddAttribute(10, "id", inputId);
        builder.AddAttribute(11, "class", "vibe-dialog-input");
        // The question is the box's name: it is not a label element, so it is said here.
        builder.AddAttribute(12, "aria-label", Message);
        builder.AddAttribute(13, "aria-required", Required ? "true" : null);
        // Where the dialog puts focus when it opens: typing starts at once.
        builder.AddAttribute(14, "data-autofocus", true);
        builder.AddAttribute(15, "value", entered);
        builder.AddAttribute(16, "oninput", EventCallback.Factory.CreateBinder(this, value => entered = value ?? string.Empty, entered));
        builder.SetUpdatesAttributeName("value");
        builder.CloseElement();
        builder.CloseElement();

        builder.OpenElement(17, "div");
        builder.AddAttribute(18, "class", "vibe-dialog-actions");

        builder.OpenElement(19, "button");
        builder.AddAttribute(20, "type", "button");
        builder.AddAttribute(21, "class", "vibe-dialog-button vibe-dialog-button-secondary");
        builder.AddAttribute(22, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, Dialog.Dismiss));
        builder.AddContent(23, CancelText);
        builder.CloseElement();

        builder.OpenElement(24, "button");
        builder.AddAttribute(25, "type", "button");
        builder.AddAttribute(26, "class", OkClass);
        builder.AddAttribute(27, "disabled", !CanAnswer);
        builder.AddAttribute(28, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, Answer));
        builder.AddContent(29, OkText);
        builder.CloseElement();

        builder.CloseElement();
        builder.CloseElement();
    }

    private void Answer()
    {
        if (CanAnswer)
        {
            Dialog.Close(Required ? entered.Trim() : entered);
        }
    }
}

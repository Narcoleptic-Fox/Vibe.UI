using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Vibe.UI.Services.Dialog;

/// <summary>
/// Shows modal dialogs and gives back how each ended.
/// </summary>
public class DialogService : IDialogService
{
    private readonly object sync = new();

    // The dialog that is showing: its id, and how to end it without an answer. Its answer is
    // typed and lives on its handle, which this class never needs to know the type of.
    private (string Id, Action Dismiss)? showing;

    /// <inheritdoc />
    public event EventHandler<DialogOpenedEventArgs>? OnDialogOpened;

    /// <inheritdoc />
    public event EventHandler<DialogClosedEventArgs>? OnDialogClosed;

    /// <inheritdoc />
    public Task ShowAlertAsync(string title, string message, string okText = "OK") =>
        ShowAsync<bool>(title, dialog => builder =>
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "vibe-dialog-content");
            builder.AddContent(2, Message(message));
            builder.OpenElement(5, "div");
            builder.AddAttribute(6, "class", "vibe-dialog-actions");
            builder.AddContent(7, Button("vibe-dialog-button vibe-dialog-button-primary", okText, () => dialog.Close(true)));
            builder.CloseElement();
            builder.CloseElement();
        });

    /// <inheritdoc />
    public async Task<bool> ShowConfirmAsync(string title, string message, string okText = "OK", string cancelText = "Cancel")
    {
        DialogResult<bool> result = await ShowAsync<bool>(title, dialog => builder =>
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "vibe-dialog-content");
            builder.AddContent(2, Message(message));
            builder.OpenElement(5, "div");
            builder.AddAttribute(6, "class", "vibe-dialog-actions");
            builder.AddContent(7, Button("vibe-dialog-button vibe-dialog-button-secondary", cancelText, () => dialog.Close(false)));
            builder.AddContent(12, Button("vibe-dialog-button vibe-dialog-button-primary", okText, () => dialog.Close(true)));
            builder.CloseElement();
            builder.CloseElement();
        });

        // Not confirmed, however it was not confirmed.
        return result.GetValueOrDefault(false);
    }

    /// <inheritdoc />
    public async Task<string?> ShowPromptAsync(string title, string message, string defaultValue = "", string okText = "OK", string cancelText = "Cancel")
    {
        string inputId = "dialog-prompt-" + Guid.NewGuid().ToString("N");
        string entered = defaultValue;

        DialogResult<string> result = await ShowAsync<string>(title, dialog => builder =>
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "vibe-dialog-content");
            builder.AddContent(2, Message(message));
            builder.OpenElement(5, "div");
            builder.AddAttribute(6, "class", "vibe-dialog-form");
            builder.OpenElement(7, "input");
            builder.AddAttribute(8, "id", inputId);
            builder.AddAttribute(9, "class", "vibe-dialog-input");
            builder.AddAttribute(10, "value", entered);
            // The question is the box's name: it is not a label element, so it is said here.
            builder.AddAttribute(11, "aria-label", message);
            // Where the dialog puts focus when it opens: typing starts at once.
            builder.AddAttribute(12, "data-autofocus", true);
            builder.AddAttribute(13, "oninput", EventCallback.Factory.Create<ChangeEventArgs>(this, e => entered = e.Value?.ToString() ?? string.Empty));
            builder.CloseElement();
            builder.CloseElement();
            builder.OpenElement(14, "div");
            builder.AddAttribute(15, "class", "vibe-dialog-actions");
            builder.AddContent(16, Button("vibe-dialog-button vibe-dialog-button-secondary", cancelText, dialog.Dismiss));
            builder.AddContent(21, Button("vibe-dialog-button vibe-dialog-button-primary", okText, () => dialog.Close(entered)));
            builder.CloseElement();
            builder.CloseElement();
        });

        return result.TryGetValue(out string? text) ? text : null;
    }

    /// <inheritdoc />
    public Task<DialogResult<TResult>> ShowAsync<TDialog, TResult>(string title, DialogParameters? parameters = null)
        where TDialog : IDialogContent<TResult> =>
        ShowAsync<TResult>(title, dialog => builder =>
        {
            builder.OpenComponent(0, typeof(TDialog));
            if (parameters is not null)
            {
                builder.AddMultipleAttributes(1, parameters.GetAll());
            }

            // After the caller's parameters, so that nothing passed by name can stand in for it.
            builder.AddComponentParameter(2, nameof(IDialogContent<TResult>.Dialog), dialog);
            builder.CloseComponent();
        });

    /// <inheritdoc />
    public Task<DialogResult<TResult>> ShowAsync<TResult>(string title, RenderFragment<DialogHandle<TResult>> content)
    {
        ArgumentNullException.ThrowIfNull(content);

        // Nothing would draw it, and the task would wait for an answer nobody can give.
        EventHandler<DialogOpenedEventArgs> opened = OnDialogOpened
            ?? throw new InvalidOperationException(
                "No DialogContainer is listening to this dialog service, so nothing would show the dialog. "
                + "Add <DialogContainer /> where it is interactive and shares this service: in an interactive "
                + "layout, or inside the interactive component that asks for the dialog. One rendered by a "
                + "static page does not count, because it belongs to the request that rendered the page.");

        DialogHandle<TResult> handle;
        lock (sync)
        {
            if (showing is not null)
            {
                throw new InvalidOperationException("A dialog is already open. Close it before opening another.");
            }

            handle = new DialogHandle<TResult>(Guid.NewGuid().ToString(), Ended);
            showing = (handle.Id, handle.Dismiss);
        }

        opened.Invoke(this, new DialogOpenedEventArgs
        {
            Id = handle.Id,
            Title = title,
            Content = content(handle),
        });

        return handle.Task;
    }

    /// <inheritdoc />
    public void Dismiss()
    {
        Action? dismiss;
        lock (sync)
        {
            dismiss = showing?.Dismiss;
        }

        dismiss?.Invoke();
    }

    // Called by a handle when its dialog is closed or dismissed. A handle whose dialog ended
    // earlier is not the one showing, and changes nothing.
    private void Ended<TResult>(DialogHandle<TResult> handle)
    {
        lock (sync)
        {
            if (showing?.Id != handle.Id)
            {
                return;
            }

            showing = null;
        }

        OnDialogClosed?.Invoke(this, new DialogClosedEventArgs { Id = handle.Id });
    }

    // The parts the built-in dialogs share. Each is a fragment of its own, with its own
    // sequence numbers written out: a number passed in is not one the renderer can rely on.
    private static RenderFragment Message(string message) => builder =>
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "vibe-dialog-message");
        builder.AddContent(2, message);
        builder.CloseElement();
    };

    private RenderFragment Button(string cssClass, string text, Action onClick) => builder =>
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "type", "button");
        builder.AddAttribute(2, "class", cssClass);
        builder.AddAttribute(3, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, onClick));
        builder.AddContent(4, text);
        builder.CloseElement();
    };
}

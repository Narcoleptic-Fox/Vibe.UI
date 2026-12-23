namespace Vibe.UI.Services.Dialog;

/// <summary>
/// What a dialog's content is given to end its own dialog. It belongs to the one dialog it was
/// made for: used after that dialog has ended, it does nothing, and it never ends a dialog
/// opened later.
/// </summary>
/// <typeparam name="TResult">The type of the answer the dialog gives.</typeparam>
public sealed class DialogHandle<TResult>
{
    private readonly TaskCompletionSource<DialogResult<TResult>> completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly Action<DialogHandle<TResult>> end;

    internal DialogHandle(string id, Action<DialogHandle<TResult>> end)
    {
        Id = id;
        this.end = end;
    }

    internal string Id { get; }

    internal Task<DialogResult<TResult>> Task => completion.Task;

    /// <summary>Closes the dialog with an answer.</summary>
    public void Close(TResult answer)
    {
        // The first to end the dialog decides how it ended. The service is told either way:
        // if this dialog is no longer the one showing, it takes no notice.
        completion.TrySetResult(DialogResult<TResult>.Answered(answer));
        end(this);
    }

    /// <summary>Closes the dialog without an answer.</summary>
    public void Dismiss()
    {
        completion.TrySetResult(DialogResult<TResult>.Dismissed);
        end(this);
    }
}

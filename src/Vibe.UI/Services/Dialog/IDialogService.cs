using Microsoft.AspNetCore.Components;
using Vibe.UI.Enums;

namespace Vibe.UI.Services.Dialog;

/// <summary>
/// Shows modal dialogs and gives back how each ended. One dialog shows at a time, drawn by the
/// <c>DialogContainer</c> on the page.
/// </summary>
public interface IDialogService
{
    /// <summary>Shows a message with one button.</summary>
    /// <returns>A task that completes when the dialog is closed, however it is closed.</returns>
    Task ShowAlertAsync(string title, string message, string okText = "OK");

    /// <summary>Asks a yes or no question.</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="message">The question.</param>
    /// <param name="okText">The text of the button that says yes.</param>
    /// <param name="cancelText">The text of the button that says no.</param>
    /// <param name="tone">The color of the button that says yes.</param>
    /// <returns>True if the OK button was pressed. False for Cancel and for a dismissal.</returns>
    Task<bool> ShowConfirmAsync(
        string title,
        string message,
        string okText = "OK",
        string cancelText = "Cancel",
        DialogTone tone = DialogTone.Primary);

    /// <summary>Asks for a line of text.</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="message">The question, which is also the text box's name.</param>
    /// <param name="defaultValue">The text the box starts with.</param>
    /// <param name="okText">The text of the button that gives the answer.</param>
    /// <param name="cancelText">The text of the button that does not.</param>
    /// <param name="required">
    /// Whether an answer has to say something. The OK button is then disabled while the box is
    /// empty or blank, and the answer comes back without spaces around it.
    /// </param>
    /// <param name="tone">The color of the OK button.</param>
    /// <returns>
    /// The text when OK or Enter was pressed, which may be empty unless <paramref name="required"/>
    /// is set. Null for Cancel and for a dismissal.
    /// </returns>
    Task<string?> ShowPromptAsync(
        string title,
        string message,
        string defaultValue = "",
        string okText = "OK",
        string cancelText = "Cancel",
        bool required = false,
        DialogTone tone = DialogTone.Primary);

    /// <summary>
    /// Shows a component as a dialog and gives back its answer. The component says what it
    /// answers with by implementing <see cref="IDialogContent{TResult}"/>, and ends the dialog
    /// through the <see cref="DialogHandle{TResult}"/> it is given.
    /// </summary>
    /// <typeparam name="TDialog">The component to show.</typeparam>
    /// <typeparam name="TResult">The type of its answer.</typeparam>
    /// <param name="title">The dialog's title.</param>
    /// <param name="parameters">Parameters for the component, by name.</param>
    Task<DialogResult<TResult>> ShowAsync<TDialog, TResult>(string title, DialogParameters? parameters = null)
        where TDialog : IDialogContent<TResult>;

    /// <summary>
    /// Shows content written in place as a dialog and gives back its answer. The content is
    /// given the <see cref="DialogHandle{TResult}"/> that ends the dialog.
    /// </summary>
    /// <typeparam name="TResult">The type of the answer.</typeparam>
    /// <param name="title">The dialog's title.</param>
    /// <param name="content">The dialog's content, given the handle that ends it.</param>
    Task<DialogResult<TResult>> ShowAsync<TResult>(string title, RenderFragment<DialogHandle<TResult>> content);

    /// <summary>
    /// Dismisses the dialog that is showing, if there is one: it ends without an answer. This
    /// is what Escape, a click outside and the close button do.
    /// </summary>
    void Dismiss();

    /// <summary>Raised when a dialog is to be shown.</summary>
    event EventHandler<DialogOpenedEventArgs> OnDialogOpened;

    /// <summary>Raised when the dialog that was showing has ended.</summary>
    event EventHandler<DialogClosedEventArgs> OnDialogClosed;
}

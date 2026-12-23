using Microsoft.AspNetCore.Components;

namespace Vibe.UI.Services.Dialog;

/// <summary>
/// A component that can be shown as a dialog giving a <typeparamref name="TResult"/>. The
/// service sets <see cref="Dialog"/>; the component calls <c>Dialog.Close(answer)</c> or
/// <c>Dialog.Dismiss()</c>. Implement the property with <c>[Parameter]</c>:
/// <code>
/// [Parameter] public DialogHandle&lt;Reason&gt; Dialog { get; set; } = default!;
/// </code>
/// The type of the answer is part of the component's type, so asking a dialog for an answer it
/// does not give does not compile.
/// </summary>
/// <typeparam name="TResult">The type of the answer the dialog gives.</typeparam>
public interface IDialogContent<TResult> : IComponent
{
    /// <summary>Ends this dialog. Set by the service.</summary>
    DialogHandle<TResult> Dialog { get; set; }
}

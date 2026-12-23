using System.Diagnostics.CodeAnalysis;

namespace Vibe.UI.Services.Dialog;

/// <summary>
/// How a dialog ended: with an answer, or dismissed without one. Dismissed is Escape, a click
/// outside, the close button, or the dialog's own "cancel". It is kept apart from the answer
/// because for many answers there is no value that could stand for it: <c>0</c> and
/// <c>false</c> are answers.
/// </summary>
/// <typeparam name="TResult">The type of the answer.</typeparam>
public readonly struct DialogResult<TResult>
{
    private readonly TResult? value;

    private DialogResult(bool answered, TResult? value)
    {
        IsAnswered = answered;
        this.value = value;
    }

    /// <summary>Whether the dialog was closed with an answer.</summary>
    [MemberNotNullWhen(true, nameof(value))]
    public bool IsAnswered { get; }

    /// <summary>Whether the dialog was dismissed without an answer.</summary>
    public bool IsDismissed => !IsAnswered;

    /// <summary>
    /// The answer. Throws when the dialog was dismissed: read <see cref="IsAnswered"/> first, or
    /// use <see cref="TryGetValue"/> or <see cref="GetValueOrDefault(TResult)"/>.
    /// </summary>
    public TResult Value => IsAnswered
        ? value
        : throw new InvalidOperationException("The dialog was dismissed, so it has no answer.");

    /// <summary>Gives the answer, if there was one.</summary>
    public bool TryGetValue([MaybeNullWhen(false)] out TResult answer)
    {
        answer = value;
        return IsAnswered;
    }

    /// <summary>The answer, or <paramref name="whenDismissed"/> if the dialog was dismissed.</summary>
    public TResult GetValueOrDefault(TResult whenDismissed) => IsAnswered ? value : whenDismissed;

    internal static DialogResult<TResult> Answered(TResult answer) => new(true, answer);

    internal static DialogResult<TResult> Dismissed => default;
}

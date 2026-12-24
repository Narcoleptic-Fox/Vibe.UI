namespace Vibe.UI.Enums;

/// <summary>
/// The color of the button that says yes in a confirm or prompt dialog.
/// </summary>
public enum DialogTone
{
    /// <summary>The primary color, for an ordinary question.</summary>
    Primary,

    /// <summary>The warning color, for an action that deserves a second look.</summary>
    Warning,

    /// <summary>The destructive color, for an action that removes something or cannot be undone.</summary>
    Destructive
}

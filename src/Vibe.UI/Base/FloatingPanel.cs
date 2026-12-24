using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Vibe.UI.Base;

/// <summary>
/// Opens a component's panel above the page, beside the element it belongs to, so that no
/// scrolling or clipping parent can cut it off.
/// </summary>
internal static class FloatingPanel
{
    /// <summary>
    /// Call once, after the first render: the script then sees the panel come and go by itself.
    /// Without the script the panel still opens, placed by its styles.
    /// </summary>
    /// <param name="js">The JS runtime.</param>
    /// <param name="modulePath">
    /// The path of vibe-floating.js. The component names it, because the CLI rewrites script paths
    /// in components only.
    /// </param>
    /// <param name="root">The element that holds the anchor, the panel and the backdrop.</param>
    /// <param name="anchor">Finds the element the panel opens beside, among the root's children.</param>
    /// <param name="panel">Finds the panel among the root's children.</param>
    /// <param name="backdrop">Finds the backdrop among the root's children, if there is one.</param>
    /// <param name="gap">The space between the anchor and the panel, in pixels.</param>
    /// <param name="matchWidth">Whether the panel is as wide as the anchor.</param>
    /// <param name="staysInDocument">
    /// Whether the panel is hidden by a class and not taken away. <paramref name="panel"/> then has
    /// to match it only while it is shown.
    /// </param>
    public static async Task WatchAsync(
        IJSRuntime js,
        string modulePath,
        ElementReference root,
        string anchor,
        string panel,
        string? backdrop = null,
        int gap = 8,
        bool matchWidth = false,
        bool staysInDocument = false)
    {
        try
        {
            // The watch lives on the root element, so the module is not needed after this.
            await using var module = await js.InvokeAsync<IJSObjectReference>("import", modulePath);
            await module.InvokeVoidAsync("watchFloatingPanel", root, anchor, panel, backdrop, gap, matchWidth, staysInDocument);
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException
            or InvalidOperationException or TaskCanceledException)
        {
            // JS interop is unavailable (prerendering, circuit teardown, or navigation).
        }
    }
}

using System.Text.Json.Serialization;

namespace Vibe.UI.Components;

/// <summary>
/// What a <see cref="VibeGrid{TGridItem}"/> asks its provider for: one page, in one order.
/// It names nothing from any server contract, so an app maps it onto its own paged query.
/// </summary>
/// <param name="Page">The page wanted, counted from zero.</param>
/// <param name="PageSize">How many items a page holds.</param>
/// <param name="SortBy">The name of the property to sort by, or null when the grid is unsorted.</param>
/// <param name="SortDescending">Whether the sort runs from high to low.</param>
/// <param name="CancellationToken">Cancelled when the grid no longer wants the answer.</param>
public readonly record struct VibeGridRequest(
    int Page,
    int PageSize,
    string? SortBy,
    bool SortDescending,
    CancellationToken CancellationToken
);

/// <summary>One page of items and how many items there are across all pages.</summary>
/// <typeparam name="TItem">The type of a row.</typeparam>
/// <param name="Items">The items on this page.</param>
/// <param name="TotalCount">The number of items on every page together.</param>
[method: JsonConstructor]
public sealed record VibeGridPage<TItem>(IReadOnlyCollection<TItem> Items, int TotalCount)
{
    /// <summary>
    /// A page from any sequence, such as a server contract's <c>IEnumerable</c>. It is read once,
    /// here, so a query that fails does so in the provider and is shown as any failure is.
    /// </summary>
    /// <param name="items">The items on this page.</param>
    /// <param name="totalCount">The number of items on every page together.</param>
    public VibeGridPage(IEnumerable<TItem> items, int totalCount)
        : this(items as IReadOnlyCollection<TItem> ?? items.ToList(), totalCount) { }
}

/// <summary>
/// A page together with the question it answered. It is what a <see cref="VibeGrid{TGridItem}"/>
/// saves while the server prerenders, so that the interactive render does not fetch the page
/// again. It is written and read as JSON, so the rows must survive that.
/// </summary>
/// <typeparam name="TItem">The type of a row.</typeparam>
/// <param name="StartIndex">The index of the page's first item among all items.</param>
/// <param name="PageSize">How many items a page holds.</param>
/// <param name="SortBy">The name of the property sorted by, or null.</param>
/// <param name="SortDescending">Whether the sort runs from high to low.</param>
/// <param name="Page">The page that answered.</param>
public sealed record VibeGridSnapshot<TItem>(
    int StartIndex,
    int PageSize,
    string? SortBy,
    bool SortDescending,
    VibeGridPage<TItem> Page
);

/// <summary>Why a <see cref="VibeGrid{TGridItem}"/> has no rows to show, and a way to try again.</summary>
/// <param name="Exception">
/// What the provider threw. Its message is written for developers: show it to users only when you
/// know that it is fit for them.
/// </param>
/// <param name="RetryAsync">
/// Moves focus to the table and asks the provider the same question again. Call it from a click.
/// </param>
public sealed record VibeGridError(Exception Exception, Func<Task> RetryAsync);

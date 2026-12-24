using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Vibe.UI.Docs.E2E.Infrastructure;

/// <summary>
/// Waits for a page to be at an address.
/// </summary>
/// <remarks>
/// Not <see cref="IPage.WaitForURLAsync(string, PageWaitForURLOptions?)"/>. In Playwright 1.61 it
/// reads the address once and only then listens for a navigation, so one that lands between the
/// two is missed: it times out with the page already where it was told to go. These ask again
/// until the address is right.
/// </remarks>
internal static class PageAddress
{
    // As long as the compatibility tests allow a navigation, the longest any test here does.
    private const float Timeout = 45000;

    public static Task ShouldComeToAsync(this IPage page, string url) =>
        Assertions.Expect(page).ToHaveURLAsync(url, new() { Timeout = Timeout });

    public static Task ShouldComeToAsync(this IPage page, Regex url) =>
        Assertions.Expect(page).ToHaveURLAsync(url, new() { Timeout = Timeout });
}

using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;

namespace Vibe.UI.Docs.E2E.Infrastructure;

/// <summary>
/// Which scoped stylesheets a page applied. An app reaches its libraries' scoped styles through
/// its own bundle, <c>{App}.styles.css</c>, which imports each library's bundle by its
/// fingerprinted name. Linking a library's bundle by hand either loses the libraries it does not
/// name (QuickGrid's) or, beside the app's bundle, loads that library twice under two addresses.
/// </summary>
public static partial class ScopedStylesheets
{
    /// <summary>The path of every stylesheet the page applied, <c>@import</c>ed ones included.</summary>
    public static Task<string[]> AppliedAsync(IPage page) =>
        page.EvaluateAsync<string[]>(
            """
            () => {
                const found = [];
                const walk = sheet => {
                    if (sheet.href) found.push(new URL(sheet.href).pathname);
                    let rules = [];
                    try { rules = [...sheet.cssRules]; } catch { return; }
                    for (const rule of rules) {
                        if (rule instanceof CSSImportRule && rule.styleSheet) walk(rule.styleSheet);
                    }
                };
                [...document.styleSheets].forEach(walk);
                return found;
            }
            """
        );

    /// <summary>Asserts that Vibe.UI's and QuickGrid's scoped bundles were each applied exactly once.</summary>
    public static async Task ShouldEachBeLoadedOnceAsync(IPage page)
    {
        string[] sheets = await AppliedAsync(page);
        string all = string.Join(", ", sheets);

        sheets.Count(path => VibeBundle().IsMatch(path))
            .ShouldBe(1, $"Vibe.UI's scoped styles, among: {all}");
        sheets.Count(path => QuickGridBundle().IsMatch(path))
            .ShouldBe(1, $"QuickGrid's scoped styles, among: {all}");
    }

    [GeneratedRegex(@"/Vibe\.UI(\.[a-z0-9]+)?\.bundle\.scp\.css$")]
    private static partial Regex VibeBundle();

    [GeneratedRegex(@"/Microsoft\.AspNetCore\.Components\.QuickGrid(\.[a-z0-9]+)?\.bundle\.scp\.css$")]
    private static partial Regex QuickGridBundle();
}

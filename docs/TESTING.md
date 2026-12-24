# Testing an app that uses Vibe.UI

[bUnit](https://bunit.dev) renders your pages with Vibe.UI's own components. The packages are all a
test project needs: there is no Vibe.UI test package.

## Setup

Reference `Vibe.UI` (and `Vibe.UI.FluentValidation`, if your app does) from the test project,
register the same services as the app, and set bUnit's JavaScript to loose:

```csharp
public class OrdersPageTests : BunitContext
{
    public OrdersPageTests()
    {
        Services.AddVibeUI();
        Services.AddVibeFluentValidation();
        Services.AddScoped<IValidator<Order>, OrderValidator>();

        JSInterop.Mode = JSRuntimeMode.Loose;
    }
}
```

bUnit has no browser, and by default it fails a test at the first JavaScript call it was not told
about. The components make such calls to move focus, and Microsoft's QuickGrid, which `VibeGrid` is
built on, loads a script of its own. Loose mode answers them all with nothing.

## Dialogs and toasts

Render the containers with the page, as your layout does. The real services then work, so a test
presses the same buttons as a user:

```csharp
var page = Render<OrdersPage>();   // holds <DialogContainer /> and <ToastContainer />

page.Find("#delete").Click();
page.WaitForAssertion(() => Assert.Contains("Delete this order?", page.Markup));

page.FindAll("button").First(button => button.TextContent.Trim() == "OK").Click();
page.WaitForAssertion(() =>
    Assert.Contains("Deleted", page.FindComponent<ToastContainer>().Markup));
```

`IDialogService` and `IToastService` are interfaces, so a test that does not care about the dialog
itself can register a stand-in after `AddVibeUI()`.

## Grids

`VibeGrid` calls its provider while it renders. Wait for the rows:

```csharp
page.WaitForAssertion(() =>
    Assert.Equal(10, page.FindAll("tbody tr[aria-rowindex]").Count));
```

QuickGrid pads a short page with blank rows; `aria-rowindex` is only on the real ones.

## What bUnit cannot show

Styles, focus, scrolling and anything else a script does need a browser test, for example with
Playwright.

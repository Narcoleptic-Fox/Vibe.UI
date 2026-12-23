using Vibe.UI.Services.Dialog;

namespace Vibe.UI.Tests.Components.Overlay;

public class DialogContainerTests : TestBase
{
    [Fact]
    public void DialogContainer_DoesNotRenderDialogInitially()
    {
        var cut = Render<DialogContainer>();

        cut.FindAll(".vibe-dialog-host").ShouldBeEmpty();
    }

    [Fact]
    public void DialogContainer_RendersDialogWhenServiceOpens()
    {
        var service = Services.GetRequiredService<IDialogService>();
        var cut = Render<DialogContainer>();

        _ = service.ShowAsync<bool>("Confirm", _ => builder => builder.AddContent(0, "Confirm body"));

        cut.WaitForAssertion(() =>
        {
            var dialog = cut.Find(".vibe-dialog-container");
            dialog.GetAttribute("role").ShouldBe("dialog");
            dialog.GetAttribute("aria-modal").ShouldBe("true");
            dialog.GetAttribute("aria-labelledby").ShouldStartWith("vibe-dialog-title-");
            cut.Find(".vibe-dialog-title").TextContent.ShouldBe("Confirm");
            cut.Find(".vibe-dialog-body").TextContent.ShouldContain("Confirm body");
        });
    }

    [Fact]
    public void DialogContainer_UsesAriaLabelFallback_WhenTitleIsMissing()
    {
        var service = Services.GetRequiredService<IDialogService>();
        var cut = Render<DialogContainer>(parameters => parameters
            .Add(p => p.AriaLabel, "Service dialog"));

        _ = service.ShowAsync<bool>("", _ => builder => builder.AddContent(0, "Body"));

        cut.WaitForAssertion(() =>
        {
            var dialog = cut.Find(".vibe-dialog-container");
            dialog.GetAttribute("aria-label").ShouldBe("Service dialog");
            dialog.HasAttribute("aria-labelledby").ShouldBeFalse();
            cut.FindAll(".vibe-dialog-header").ShouldBeEmpty();
            cut.Find(".vibe-dialog-body").TextContent.ShouldContain("Body");
        });
    }

    [Fact]
    public void DialogContainer_CloseButtonClosesServiceDialog()
    {
        var service = Services.GetRequiredService<IDialogService>();
        var cut = Render<DialogContainer>();
        var task = service.ShowAsync<bool>("Closable", _ => builder => builder.AddContent(0, "Body"));
        cut.WaitForAssertion(() => cut.Find(".vibe-dialog-close").ShouldNotBeNull());

        cut.Find(".vibe-dialog-close").Click();

        task.IsCompletedSuccessfully.ShouldBeTrue();
        cut.WaitForAssertion(() => cut.FindAll(".vibe-dialog-host").ShouldBeEmpty());
    }

    [Fact]
    public void DialogContainer_BackdropClickHonorsCloseSetting()
    {
        var service = Services.GetRequiredService<IDialogService>();
        var cut = Render<DialogContainer>(parameters => parameters
            .Add(p => p.CloseOnBackdropClick, false));

        _ = service.ShowAsync<bool>("Sticky", _ => builder => builder.AddContent(0, "Body"));
        cut.WaitForAssertion(() => cut.Find(".vibe-dialog-overlay").ShouldNotBeNull());

        cut.Find(".vibe-dialog-overlay").Click();

        cut.Find(".vibe-dialog-host").ShouldNotBeNull();
    }

    [Fact]
    public void DialogContainer_HidesCloseButtonWhenDisabled()
    {
        var service = Services.GetRequiredService<IDialogService>();
        var cut = Render<DialogContainer>(parameters => parameters
            .Add(p => p.ShowCloseButton, false));

        _ = service.ShowAsync<bool>("No Close", _ => builder => builder.AddContent(0, "Body"));

        cut.WaitForAssertion(() => cut.Find(".vibe-dialog-header").ShouldNotBeNull());
        cut.FindAll(".vibe-dialog-close").ShouldBeEmpty();
    }

    [Fact]
    public void DialogContainer_PreservesCustomClassAndAttributes()
    {
        var service = Services.GetRequiredService<IDialogService>();
        var cut = Render<DialogContainer>(parameters => parameters
            .Add(p => p.Class, "global-dialog-host")
            .AddUnmatched("data-host", "dialog"));

        _ = service.ShowAsync<bool>("Host", _ => builder => builder.AddContent(0, "Body"));

        cut.WaitForAssertion(() =>
        {
            var host = cut.Find(".vibe-dialog-host");
            host.ClassList.ShouldContain("global-dialog-host");
            host.GetAttribute("data-host").ShouldBe("dialog");
        });
    }

    [Fact]
    public void DialogContainer_UnsubscribesFromServiceEvents_OnDispose()
    {
        var service = Services.GetRequiredService<IDialogService>();
        var cut = Render<DialogContainer>();

        cut.Instance.Dispose();

        // With its only container gone the service has nothing to draw a dialog, and says so.
        Should.Throw<InvalidOperationException>(() =>
            service.ShowAsync<bool>("Disposed", _ => builder => builder.AddContent(0, "Body")));

        cut.FindAll(".vibe-dialog-host").ShouldBeEmpty();
    }
}

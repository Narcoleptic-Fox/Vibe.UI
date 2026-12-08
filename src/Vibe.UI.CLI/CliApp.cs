using Spectre.Console.Cli;
using Vibe.UI.CLI.Commands;

namespace Vibe.UI.CLI;

/// <summary>
/// The command tree of <c>vibe</c>. Program.cs runs it; the tests run the same tree, so a
/// command name that is registered wrongly fails a test.
/// </summary>
public static class CliApp
{
    public static void Configure(IConfigurator config)
    {
        config.SetApplicationName("vibe");

        config.AddCommand<InitCommand>("init")
            .WithDescription("Initialize Vibe.UI in your project")
            .WithExample(new[] { "init" });

        config.AddCommand<AddCommand>("add")
            .WithDescription("Add a component to your project")
            .WithExample(new[] { "add", "button" })
            .WithExample(new[] { "add", "dialog" });

        config.AddCommand<ListCommand>("list")
            .WithDescription("List all available components")
            .WithExample(new[] { "list" });

        config.AddCommand<UpdateCommand>("update")
            .WithDescription("Update Vibe.UI components")
            .WithExample(new[] { "update" });

        config.AddBranch("theme", theme =>
        {
            theme.SetDescription("Apply a theme to an initialized project");
            theme.AddCommand<ThemeApplyCommand>("apply")
                .WithDescription("Write a theme file's colors into wwwroot/css/vibe-base.css")
                .WithExample(new[] { "theme", "apply", "brand-theme.json" });
        });

        config.AddCommand<CssCommand>("css")
            .WithDescription("Generate CSS using Vibe.UI.CSS JIT engine")
            .WithExample(new[] { "css" })
            .WithExample(new[] { "css", ".", "-o", "wwwroot/css/Vibe.UI.CSS" })
            .WithExample(new[] { "css", "--watch" })
            .WithExample(new[] { "css", "--scan-only" });
    }
}

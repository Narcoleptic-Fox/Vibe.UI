using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;
using Vibe.UI.CLI.Services;
using Vibe.UI.CLI.Theming;

namespace Vibe.UI.CLI.Commands;

/// <summary>
/// <c>vibe theme apply &lt;file&gt;</c>: writes a theme file into an initialised project's
/// <c>vibe-base.css</c>, as <c>vibe init --theme</c> does for a new one.
/// </summary>
public class ThemeApplyCommand : AsyncCommand<ThemeApplyCommand.Settings>
{
    public class Settings : CommandSettings
    {
        [Description(
            "The theme file (the themes/*.json format: a name, then light and dark token maps)"
        )]
        [CommandArgument(0, "<file>")]
        public string ThemePath { get; init; } = string.Empty;

        [Description("Project directory path")]
        [CommandOption("-p|--path")]
        [DefaultValue(".")]
        public string ProjectPath { get; init; } = ".";
    }

    public Task<int> ExecuteAsync(CommandContext context, Settings settings) =>
        ExecuteAsync(context, settings, CancellationToken.None);

    protected override async Task<int> ExecuteAsync(
        CommandContext context,
        Settings settings,
        CancellationToken cancellationToken
    )
    {
        var requestedProjectPath = Path.GetFullPath(settings.ProjectPath);
        var projectPath = await new ProjectService().ResolveInitializedProjectPathAsync(
            requestedProjectPath
        );

        if (await new ConfigService().LoadConfigAsync(projectPath) is null)
        {
            AnsiConsole.MarkupLine(
                "[red]Error:[/] Vibe.UI is not initialized in this project. Run [yellow]vibe init --theme <file>[/] instead."
            );
            return 1;
        }

        var themePath = Path.GetFullPath(settings.ThemePath);
        var stylesheetPath = Path.Combine(projectPath, ThemeInstaller.StylesheetRelativePath);

        ThemeDefinition theme;
        string rendered;
        try
        {
            theme = ThemeInstaller.LoadFile(themePath);
            rendered = ThemeInstaller.Render(stylesheetPath, theme);
        }
        catch (ThemeException exception)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] {Markup.Escape(exception.Message)}");
            AnsiConsole.MarkupLine("[grey]Nothing was written.[/]");
            return 1;
        }

        await File.WriteAllTextAsync(stylesheetPath, rendered, cancellationToken);

        AnsiConsole.MarkupLine(
            $"[green]✓[/] Applied {Markup.Escape(theme.Name)} to {Markup.Escape(stylesheetPath)}"
        );
        ThemeInstaller.ReportContrast(theme, AnsiConsole.Console);
        return 0;
    }
}

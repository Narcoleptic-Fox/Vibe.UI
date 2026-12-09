using Spectre.Console;
using Spectre.Console.Cli;
using Vibe.UI.CLI;
using Vibe.UI.CLI.Commands;
using Vibe.UI.CLI.Infrastructure;

var app = new CommandApp();

app.Configure(CliApp.Configure);

// Machine-readable output must be nothing but the data, so the banner is skipped for it.
var showBanner = !args.Contains(ListCommand.NamesOption);

// Display banner
if (showBanner)
{
    AnsiConsole.Write(
        new FigletText("Vibe.UI")
            .Centered()
            .Color(Color.Blue));

    AnsiConsole.MarkupLine($"[grey]v{CliVersion.Current}[/]\n");
}

return await app.RunAsync(args);


using Lab5.CLI.Commands;
using Lab5.CLI.Parsing;
using Lab5.CLI.Presenter;

namespace Lab5.CLI.Repl;

public class ReplEngine(IEnumerable<ICommand> commands, ConsolePresenter ui, Func<string> promptProvider)
{
    private readonly Dictionary<string, ICommand> _commands = commands.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);

    public void Run()
    {
        ui.ShowInfo("Type 'help' for commands or 'exit' to quit.");
        while (true)
        {
            ui.ShowPrompt(promptProvider());
            string? line = ui.ReadCommand();
            if (string.IsNullOrWhiteSpace(line)) continue;

            var parsed = CommandLineParser.Parse(line);
            if (parsed.Name == "exit") break;

            if (parsed.Name == "help")
            {
                foreach (var cmd in _commands.Values)
                    ui.ShowInfo($"  {cmd.Description}");
                ui.ShowInfo("  exit - exit the application");
                continue;
            }

            if (_commands.TryGetValue(parsed.Name, out var command))
                command.Execute(parsed);
            else
                ui.ShowError($"Unknown command '{parsed.Name}'. Type 'help'.");
        }
    }
}

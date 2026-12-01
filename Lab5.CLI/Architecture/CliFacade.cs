using Lab5.CLI.Rendering;
using Lab5.Core.Abstractions;

namespace Lab5.CLI.Architecture;

/// <summary>
/// Патерн Facade (UML: CLI): єдина точка входу для керування консоллю,
/// реєстрації стратегій команд, парсингу вводу та рендерингу сутностей.
/// </summary>
public class CliFacade(IDisplay display, ArgParser? parser = null)
{
    private readonly ArgParser _parser = parser ?? new ArgParser();
    private readonly List<ICommandStrategy> _strategies = [];

    public IDisplay Display { get; } = display;
    public IReadOnlyList<ICommandStrategy> Strategies => _strategies.AsReadOnly();

    public CliFacade UseStrategy(ICommandStrategy strategy)
    {
        _strategies.Add(strategy);
        return this;
    }

    public void DisplayItem<T>(IRenderer<T> renderer, T item)
    {
        var transformed = renderer.Transform(item);
        string output = renderer.Render(transformed);
        Display.WriteLine(output);
    }

    public bool ExecCommand(string rawInput)
    {
        var args = _parser.ParseArgs(rawInput);
        if (string.IsNullOrEmpty(args.CommandName))
            return true;

        foreach (var strategy in _strategies)
        {
            if (strategy.ExecCommand(args.CommandName, args))
                return true;
        }

        CliGraphic.PrintStatus(Display, "ERROR", $"Невідома команда '{args.CommandName}'. Введіть 'help' для списку команд.");
        return false;
    }
}

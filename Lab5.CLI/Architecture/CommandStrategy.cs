namespace Lab5.CLI.Architecture;

/// <summary>
/// Інкапсулює окрему консольну команду, її опис та обробник виконання.
/// </summary>
public sealed class CliCommand(string name, string usage, string description, Action<Args> handler)
{
    public string Name { get; } = name;
    public string Usage { get; } = usage;
    public string Description { get; } = description;
    public Action<Args> Handler { get; } = handler;
}

/// <summary>
/// Патерн Strategy: інтерфейс категорії команд для консольного інтерфейсу.
/// </summary>
public interface ICommandStrategy
{
    string CategoryName { get; }
    IReadOnlyCollection<string> GetCommandSelectors();
    void RegisterCommand(string name, string usage, string description, Action<Args> handler);
    bool ExecCommand(string selector, Args args);
    IEnumerable<CliCommand> GetAllCommands();
}

/// <summary>
/// Базова реалізація стратегії категорії команд.
/// </summary>
public abstract class CommandStrategyBase(string categoryName) : ICommandStrategy
{
    private readonly Dictionary<string, CliCommand> _commands = new(StringComparer.OrdinalIgnoreCase);

    public string CategoryName { get; } = categoryName;

    public IReadOnlyCollection<string> GetCommandSelectors() => _commands.Keys;

    public void RegisterCommand(string name, string usage, string description, Action<Args> handler)
    {
        _commands[name] = new CliCommand(name, usage, description, handler);
    }

    public bool ExecCommand(string selector, Args args)
    {
        if (_commands.TryGetValue(selector, out var command))
        {
            command.Handler(args);
            return true;
        }
        return false;
    }

    public IEnumerable<CliCommand> GetAllCommands() => _commands.Values;
}

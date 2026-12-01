using Lab5.CLI.Parsing;

namespace Lab5.CLI.Commands;

public interface ICommand
{
    string Name { get; }
    string Description { get; }
    void Execute(ParsedCommand args);
}

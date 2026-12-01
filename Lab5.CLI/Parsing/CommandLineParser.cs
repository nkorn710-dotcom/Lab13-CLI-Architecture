using System.Text.RegularExpressions;

namespace Lab5.CLI.Parsing;

public class ParsedCommand(string name, List<string> positionalArgs, Dictionary<string, string?> options)
{
    public string Name { get; } = name;
    public IReadOnlyList<string> PositionalArgs { get; } = positionalArgs;
    public IReadOnlyDictionary<string, string?> Options { get; } = options;

    public bool HasOption(string opt) => Options.ContainsKey(opt);
    public string? GetOptionValue(string opt) => Options.TryGetValue(opt, out var val) ? val : null;
}

public static partial class CommandLineParser
{
    [GeneratedRegex("""[\""].+?[\""]|[^ ]+""")]
    private static partial Regex TokenRegex();

    public static ParsedCommand Parse(string input)
    {
        var tokens = TokenRegex()
            .Matches(input.Trim())
            .Select(m => m.Value.Trim('"'))
            .ToList();

        if (tokens.Count == 0)
            return new ParsedCommand(string.Empty, [], []);

        string name = tokens[0].ToLowerInvariant();
        var positional = new List<string>();
        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < tokens.Count; i++)
        {
            string token = tokens[i];
            if (token.StartsWith('-'))
            {
                if (i + 1 < tokens.Count && !tokens[i + 1].StartsWith('-'))
                {
                    options[token] = tokens[i + 1];
                    i++;
                }
                else
                {
                    options[token] = null;
                }
            }
            else
            {
                positional.Add(token);
            }
        }

        return new ParsedCommand(name, positional, options);
    }
}

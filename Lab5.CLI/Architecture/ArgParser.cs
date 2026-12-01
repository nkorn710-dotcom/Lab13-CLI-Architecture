namespace Lab5.CLI.Architecture;

public sealed class Args(string commandName, IReadOnlyList<string> positional, IReadOnlyDictionary<string, string> options, string rawInput)
{
    public string CommandName { get; } = commandName;
    public IReadOnlyList<string> Positional { get; } = positional;
    public IReadOnlyDictionary<string, string> Options { get; } = options;
    public string RawInput { get; } = rawInput;

    public string GetPositional(int index, string fallback = "") =>
        index >= 0 && index < Positional.Count ? Positional.ElementAt(index) : fallback;

    public int GetIntOption(string key, int fallback) =>
        Options.TryGetValue(key, out var val) && int.TryParse(val, out int parsed) ? parsed : fallback;

    public double GetDoubleOption(string key, double fallback) =>
        Options.TryGetValue(key, out var val) && double.TryParse(val, System.Globalization.CultureInfo.InvariantCulture, out double parsed) ? parsed : fallback;
}

public class ArgParser
{
    public Args ParseArgs(string rawInput)
    {
        var tokens = Tokenize(rawInput);
        if (tokens.Count == 0)
            return new Args(string.Empty, [], new Dictionary<string, string>(), rawInput);

        string cmd = tokens.First().ToLowerInvariant();
        var positional = new List<string>();
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < tokens.Count; i++)
        {
            string token = tokens.ElementAt(i);
            if (token.StartsWith("--") && token.Length > 2)
            {
                string key = token[2..];
                if (i + 1 < tokens.Count && !tokens.ElementAt(i + 1).StartsWith("--"))
                    options[key] = tokens.ElementAt(++i);
                else
                    options[key] = "true";
            }
            else
            {
                positional.Add(token);
            }
        }

        return new Args(cmd, positional, options, rawInput);
    }

    private static List<string> Tokenize(string input)
    {
        var result = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;

        foreach (char c in input.Trim())
        {
            if (c == '"') inQuotes = !inQuotes;
            else if (char.IsWhiteSpace(c) && !inQuotes)
            {
                if (current.Length > 0) { result.Add(current.ToString()); current.Clear(); }
            }
            else current.Append(c);
        }
        if (current.Length > 0) result.Add(current.ToString());
        return result;
    }
}

using Lab5.Core.Abstractions;

namespace Lab5.CLI.Presenter;

public class ConsolePresenter(IDisplay display)
{
    public void ShowInfo(string message) => display.WriteLine(message);
    public void ShowError(string message) => display.WriteLine($"[ERROR]: {message}");
    public void ShowSuccess(string message) => display.WriteLine($"[OK]: {message}");

    public string Ask(string prompt)
    {
        display.Write($"{prompt}: ");
        return display.ReadLine()?.Trim() ?? "";
    }

    public void ShowPrompt(string prefix) => display.Write($"{prefix}> ");
    public string? ReadCommand() => display.ReadLine();
}

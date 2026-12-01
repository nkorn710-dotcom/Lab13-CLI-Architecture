using Lab5.Core.Abstractions;

namespace Lab5.CLI.Rendering;

/// <summary>
/// Стратегія форматування та візуалізації об'єктів типу T у консолі (UML: IRenderer<T>).
/// </summary>
public interface IRenderer<T>
{
    string Render(T item);
    T Transform(T item) => item;
}

/// <summary>
/// Допоміжні консольні графічні елементи: банери, рамки, таблиці та статусні повідомлення.
/// </summary>
public static class CliGraphic
{
    public static void PrintBanner(IDisplay display, string title, string subtitle)
    {
        string line = new('═', 74);
        display.WriteLine($"╔{line}╗");
        display.WriteLine($"║ {title,-72} ║");
        display.WriteLine($"║ {subtitle,-72} ║");
        display.WriteLine($"╚{line}╝");
    }

    public static void PrintSection(IDisplay display, string header)
    {
        display.WriteLine($"\n--- {header} ---");
    }

    public static void PrintStatus(IDisplay display, string tag, string message)
    {
        display.WriteLine($"[{tag}] {message}");
    }
}


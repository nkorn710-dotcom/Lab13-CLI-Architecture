namespace Lab5.Core.Patterns;

/// <summary>
/// Поведінковий шаблон Memento (Знімок):
/// інкапсулює серіалізований стан гри на певний момент часу.
/// </summary>
public sealed class GameMemento
{
    internal string SerializedState { get; }
    public string Label { get; }
    public DateTime CreatedAt { get; }

    internal GameMemento(string serializedState, string label)
    {
        SerializedState = serializedState;
        Label = label;
        CreatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Опікун (Caretaker) у шаблоні Memento:
/// зберігає стек знімків гри та дозволяє виконувати відкат стану (Undo),
/// не маючи доступу до внутрішньої структури збережених даних.
/// </summary>
public class GameSaveCaretaker
{
    private readonly Stack<GameMemento> _history = new();

    public int Count => _history.Count;

    public void Push(GameMemento memento) => _history.Push(memento);

    public GameMemento? Pop() => _history.Count > 0 ? _history.Pop() : null;
}

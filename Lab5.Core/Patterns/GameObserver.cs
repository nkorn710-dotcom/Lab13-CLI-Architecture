namespace Lab5.Core.Patterns;

/// <summary>
/// Поведінковий шаблон Observer (Спостерігач):
/// інтерфейс підписника на події зміни стану ігрового світу.
/// </summary>
public interface IGameObserver
{
    void OnGameEvent(string eventType, string message);
}

/// <summary>
/// Конкретний спостерігач: веде журнал бойових та ігрових подій у пам'яті.
/// </summary>
public class GameEventLoggerObserver : IGameObserver
{
    private readonly List<string> _entries = [];

    public IReadOnlyList<string> Entries => _entries;

    public void OnGameEvent(string eventType, string message)
    {
        _entries.Add($"[{eventType}] {message}");
    }
}

/// <summary>
/// Видавець подій (Subject), який керує списком спостерігачів.
/// </summary>
public class GameEventPublisher
{
    private readonly List<IGameObserver> _observers = [];

    public void Subscribe(IGameObserver observer)
    {
        if (!_observers.Contains(observer))
            _observers.Add(observer);
    }

    public void Unsubscribe(IGameObserver observer)
    {
        _observers.Remove(observer);
    }

    public void Notify(string eventType, string message)
    {
        foreach (var observer in _observers)
        {
            observer.OnGameEvent(eventType, message);
        }
    }
}

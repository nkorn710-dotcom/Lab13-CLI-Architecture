namespace Lab5.Core.Abstractions;

public interface IDisplay
{
    void WriteLine(string message = "");
    void Write(string message);
    string? ReadLine();
}

public interface IDataStorage<T>
{
    void Save(string filePath, T data);
    T? Load(string filePath);
}

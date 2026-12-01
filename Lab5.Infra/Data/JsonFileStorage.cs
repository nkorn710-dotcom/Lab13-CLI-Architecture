using System.Text.Json;
using Lab5.Core.Abstractions;

namespace Lab5.Infra.Data;

public class JsonFileStorage<T> : IDataStorage<T>
{
    private static readonly JsonSerializerOptions _options = new() { WriteIndented = true };

    public void Save(string filePath, T data)
    {
        string json = JsonSerializer.Serialize(data, _options);
        File.WriteAllText(filePath, json);
    }

    public T? Load(string filePath)
    {
        if (!File.Exists(filePath)) return default;
        string json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<T>(json, _options);
    }
}

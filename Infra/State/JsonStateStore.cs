using System.IO;
using System.Text.Json;
using VocabToast.Core.Abstractions;
using VocabToast.Core.Models;

namespace VocabToast.Infra.State;

public class JsonStateStore : IStateStore
{
    private readonly string _file;
    private static readonly JsonSerializerOptions _opt = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public JsonStateStore(string filePath)
    {
        _file = filePath;
    }

    public Dictionary<string, ReviewProgress> Load()
    {
        try
        {
            if (!File.Exists(_file)) return new();
            var json = File.ReadAllText(_file);
            return JsonSerializer.Deserialize<Dictionary<string, ReviewProgress>>(json, _opt) ?? new();
        }
        catch
        {
            return new();
        }
    }

    public void Save(Dictionary<string, ReviewProgress> state)
    {
        var dir = Path.GetDirectoryName(_file);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(state, _opt);
        File.WriteAllText(_file, json);
    }
}
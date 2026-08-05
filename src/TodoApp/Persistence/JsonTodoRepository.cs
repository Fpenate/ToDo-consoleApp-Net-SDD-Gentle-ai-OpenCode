using System.Text.Json;
using TodoApp.Models;

namespace TodoApp.Persistence;

public sealed class JsonTodoRepository : ITodoRepository
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly string _path;
    private readonly TimeProvider _clock;
    private readonly TextWriter? _warningLog;

    public JsonTodoRepository(string? path = null, TimeProvider? clock = null, TextWriter? warningLog = null)
    {
        _path = path ?? Path.Combine(Environment.CurrentDirectory, "todos.json");
        _clock = clock ?? TimeProvider.System;
        _warningLog = warningLog;
    }

    public IReadOnlyList<TodoItem> Load()
    {
        if (!File.Exists(_path))
        {
            return Array.Empty<TodoItem>();
        }

        var bytes = File.ReadAllBytes(_path);
        if (bytes.Length == 0)
        {
            return Array.Empty<TodoItem>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<TodoItem>>(bytes, Options) ?? new List<TodoItem>();
        }
        catch (JsonException ex)
        {
            QuarantineCorruptFile(ex);
            return Array.Empty<TodoItem>();
        }
    }

    public void Save(IReadOnlyList<TodoItem> items)
    {
        var json = JsonSerializer.Serialize(items, Options);
        var tmp = $"{_path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(fs))
            {
                writer.Write(json);
                writer.Flush();
                fs.Flush(true);
            }

            File.Move(tmp, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmp))
            {
                File.Delete(tmp);
            }
        }
    }

    private void QuarantineCorruptFile(JsonException ex)
    {
        var quarantineName =
            $"{Path.GetFileName(_path)}.corrupt-{_clock.GetUtcNow():yyyyMMddHHmmssfff}-" +
            Guid.NewGuid().ToString("N")[..8];
        var quarantinePath = Path.Combine(Path.GetDirectoryName(_path) ?? ".", quarantineName);
        File.Move(_path, quarantinePath);
        _warningLog?.WriteLine(
            $"Warning: {Path.GetFileName(_path)} contains corrupt JSON ({ex.Message}). " +
            $"Backed up to {quarantineName}; starting with an empty list.");
    }
}

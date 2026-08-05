using TodoApp.Models;
using TodoApp.Persistence;

namespace TodoApp.Tests;

public class JsonTodoRepositoryTests
{
    [Fact]
    public void Load_MissingFile_ReturnsEmpty()
    {
        var dir = CreateTempDir();
        try
        {
            var repo = new JsonTodoRepository(Path.Combine(dir, "todos.json"));

            var items = repo.Load();

            Assert.Empty(items);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Load_EmptyFile_ReturnsEmpty()
    {
        var dir = CreateTempDir();
        try
        {
            var path = Path.Combine(dir, "todos.json");
            File.WriteAllBytes(path, Array.Empty<byte>());
            var repo = new JsonTodoRepository(path);

            var items = repo.Load();

            Assert.Empty(items);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Load_CorruptJson_QuarantinesWarnsAndReturnsEmpty()
    {
        var dir = CreateTempDir();
        try
        {
            var path = Path.Combine(dir, "todos.json");
            File.WriteAllText(path, "{ this is not valid json !!!");
            var warnings = new StringWriter();
            var repo = new JsonTodoRepository(path, warningLog: warnings);

            var items = repo.Load();

            Assert.Empty(items);
            Assert.False(File.Exists(path), "corrupt source must be moved away, not left behind");
            var quarantined = Directory.GetFiles(dir, "todos.json.corrupt-*");
            Assert.Single(quarantined);
            Assert.StartsWith("todos.json.corrupt-", Path.GetFileName(quarantined[0]));
            Assert.Contains("corrupt", warnings.ToString(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void SaveLoad_RoundTrip_PreservesTasks()
    {
        var dir = CreateTempDir();
        try
        {
            var path = Path.Combine(dir, "todos.json");
            var repo = new JsonTodoRepository(path);
            var expected = new[]
            {
                new TodoItem(1, "Buy milk", new DateTimeOffset(2026, 8, 5, 9, 30, 0, TimeSpan.Zero), null),
                new TodoItem(
                    2,
                    "Call dentist",
                    new DateTimeOffset(2026, 8, 5, 10, 0, 0, TimeSpan.Zero),
                    new DateTimeOffset(2026, 8, 5, 11, 0, 0, TimeSpan.Zero)),
            };

            repo.Save(expected);
            var actual = repo.Load();

            Assert.Equal(expected, actual);
            Assert.All(actual, t =>
            {
                Assert.Equal("+00:00", t.CreatedAt.ToString("zzz"), ignoreCase: true);
                if (t.CompletedAt is { } completedAt)
                {
                    Assert.Equal("+00:00", completedAt.ToString("zzz"), ignoreCase: true);
                }
            });
            // int contract: ids serialize as JSON numbers, never as strings.
            var json = File.ReadAllText(path);
            Assert.Contains("\"id\": 1", json);
            Assert.Contains("\"id\": 2", json);
            Assert.DoesNotContain("\"id\": \"", json);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Save_UsesAtomicRename_NoTmpResidue()
    {
        var dir = CreateTempDir();
        try
        {
            var path = Path.Combine(dir, "todos.json");
            var repo = new JsonTodoRepository(path);

            repo.Save(new[]
            {
                new TodoItem(1, "Task", new DateTimeOffset(2026, 8, 5, 0, 0, 0, TimeSpan.Zero), null),
            });

            Assert.True(File.Exists(path), "destination must exist after save");
            Assert.Empty(Directory.GetFiles(dir, "*.tmp"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void DefaultPath_UsesTodosJsonInProjectFolder()
    {
        var defaultPath = Path.Combine(Environment.CurrentDirectory, "todos.json");
        var repo = new JsonTodoRepository();
        try
        {
            repo.Save(new[]
            {
                new TodoItem(1, "Default", new DateTimeOffset(2026, 8, 5, 0, 0, 0, TimeSpan.Zero), null),
            });

            Assert.True(File.Exists(defaultPath), "default repository must write to todos.json in the project folder");
        }
        finally
        {
            File.Delete(defaultPath);
        }
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "TodoAppRepoTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }
}

using TodoApp.Models;
using TodoApp.Persistence;
using TodoApp.Services;
using TodoApp.UI;

namespace TodoApp.Tests;

// Class named MenuTests (not MenuLoopTests) so `dotnet test --filter MenuTests`
// matches: vstest's bare-string filter substrings the fully-qualified name.
public class MenuTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 8, 5, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Run_DisplaysAllFiveOptions()
    {
        var (loop, output) = CreateLoop("0\n");

        loop.Run();

        var text = output.ToString();
        Assert.Contains("1. Add task", text);
        Assert.Contains("2. List pending tasks", text);
        Assert.Contains("3. List completed tasks", text);
        Assert.Contains("4. Complete task", text);
        Assert.Contains("0. Exit", text);
    }

    [Fact]
    public void Run_ExitOption0_Terminates()
    {
        var (loop, output) = CreateLoop("0\n");

        loop.Run();

        var text = output.ToString();
        Assert.Contains("0. Exit", text);
        Assert.DoesNotContain("Invalid option.", text);
    }

    [Fact]
    public void Run_InvalidOption_ShowsErrorAndReprompts()
    {
        var (loop, output) = CreateLoop("9\n0\n");

        loop.Run();

        var text = output.ToString();
        Assert.Contains("Invalid option.", text);
        Assert.True(CountOccurrences(text, "0. Exit") >= 2,
            $"menu must be re-displayed after invalid input; saw '0. Exit' {CountOccurrences(text, "0. Exit")} time(s)");
    }

    [Fact]
    public void Run_AddListCompleteExit_EndToEnd()
    {
        var seededId = Guid.NewGuid();
        var seededIdPrefix = seededId.ToString("N")[..8];
        var seed = new TodoItem(seededId, "Existing task", FixedNow.AddMinutes(-1), null);
        var (loop, output) = CreateLoop($"1\nBuy milk\n2\n4\n{seededId}\n3\n0\n", seed);

        loop.Run();

        var text = output.ToString();
        Assert.Contains("Added: Buy milk", text);
        Assert.Contains($"[ ] {seededIdPrefix} Existing task", text);
        // "Buy milk" gets a runtime-generated Id, so assert the shape: [ ] + 8-hex prefix + title.
        Assert.Matches(@"\[ \] [0-9a-f]{8} Buy milk", text);
        Assert.Contains($"[x] {seededIdPrefix} Existing task", text);
        Assert.DoesNotContain("Invalid option.", text);
    }

    [Fact]
    public void Run_ListPending_ShowsIdPrefix()
    {
        var id = Guid.NewGuid();
        var idPrefix = id.ToString("N")[..8];
        var seed = new TodoItem(id, "Buy milk", FixedNow, null);
        var (loop, output) = CreateLoop("2\n0\n", seed);

        loop.Run();

        var text = output.ToString();
        Assert.Contains($"[ ] {idPrefix} Buy milk", text);
    }

    [Fact]
    public void Run_ListCompleted_ShowsIdPrefix()
    {
        var id = Guid.NewGuid();
        var idPrefix = id.ToString("N")[..8];
        var seed = new TodoItem(id, "Buy milk", FixedNow, FixedNow.AddMinutes(1));
        var (loop, output) = CreateLoop("3\n0\n", seed);

        loop.Run();

        var text = output.ToString();
        Assert.Contains($"[x] {idPrefix} Buy milk", text);
    }

    [Fact]
    public void Run_BlankTitle_ShowsErrorAndReprompts()
    {
        var (loop, output) = CreateLoop("1\n   \nBuy milk\n0\n");

        loop.Run();

        var text = output.ToString();
        Assert.Contains("Title must not be blank.", text);
        Assert.Contains("Added: Buy milk", text);
    }

    [Fact]
    public void Run_InvalidTaskId_ShowsErrorAndReprompts()
    {
        var unknownId = Guid.NewGuid();
        var (loop, output) = CreateLoop($"4\nnot-a-guid\n{unknownId}\n0\n");

        loop.Run();

        var text = output.ToString();
        Assert.Contains("Invalid task Id.", text);
        Assert.Contains("Task not found.", text);
    }

    private static (MenuLoop Loop, StringWriter Output) CreateLoop(string input, params TodoItem[] seed)
    {
        var repository = new FakeTodoRepository(seed);
        var service = new TodoService(repository, new FakeTimeProvider());
        var output = new StringWriter();
        var loop = new MenuLoop(service, new StringReader(input), output);
        return (loop, output);
    }

    private static int CountOccurrences(string text, string needle)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += needle.Length;
        }

        return count;
    }

    private sealed class FakeTodoRepository : ITodoRepository
    {
        private List<TodoItem> _items;

        public FakeTodoRepository(params TodoItem[] seed) => _items = seed.ToList();

        public IReadOnlyList<TodoItem> Load() => _items;

        public void Save(IReadOnlyList<TodoItem> items) => _items = items.ToList();
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => FixedNow;
    }
}

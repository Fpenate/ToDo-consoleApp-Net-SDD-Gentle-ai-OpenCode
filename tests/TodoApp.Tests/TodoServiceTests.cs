using TodoApp.Models;
using TodoApp.Persistence;
using TodoApp.Services;

namespace TodoApp.Tests;

public class TodoServiceTests
{
    private static readonly DateTimeOffset FixedUtc =
        new(2026, 8, 5, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Add_ValidTitle_ReturnsTaskWithUtcCreatedAt()
    {
        var (service, repo) = CreateService();

        var task = service.Add("Buy milk");

        Assert.Equal(1, task.Id);
        Assert.Equal("Buy milk", task.Title);
        Assert.Equal(FixedUtc, task.CreatedAt);
        Assert.Equal(TimeSpan.Zero, task.CreatedAt.Offset);
        Assert.False(task.IsCompleted);
        Assert.Null(task.CompletedAt);
        Assert.Equal(1, repo.SaveCount);
        Assert.Single(repo.Items);
        Assert.Equal(task.Id, repo.Items[0].Id);
    }

    [Fact]
    public void Add_FirstTask_GetsId1()
    {
        var (service, repo) = CreateService();

        var first = service.Add("First");

        Assert.Equal(1, first.Id);
        Assert.Equal(1, repo.Items[0].Id);
    }

    [Fact]
    public void Add_SecondTask_GetsId2()
    {
        var (service, _) = CreateService();

        service.Add("First");
        var second = service.Add("Second");

        Assert.Equal(2, second.Id);
    }

    [Fact]
    public void Add_EmptyRepository_FirstTaskGetsId1()
    {
        // Empty loaded list must not crash Max() and must fall back to 1 (design AD-7).
        var (service, repo) = CreateService(Array.Empty<TodoItem>());

        var task = service.Add("Only");

        Assert.Equal(1, task.Id);
        Assert.Single(repo.Items);
        Assert.Equal(1, repo.Items[0].Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Add_BlankTitle_ThrowsAndPersistsNothing(string title)
    {
        var (service, repo) = CreateService();

        var ex = Assert.Throws<ArgumentException>(() => service.Add(title));

        Assert.Equal("title", ex.ParamName);
        Assert.Empty(repo.Items);
        Assert.Equal(0, repo.SaveCount);
    }

    [Fact]
    public void ListPending_OnlyPending_OrderedByCreatedAt()
    {
        var (service, _) = CreateService(
            new TodoItem(1, "Pending A", FixedUtc.AddHours(1), null),
            new TodoItem(2, "Completed B", FixedUtc.AddHours(2), FixedUtc.AddHours(3)),
            new TodoItem(3, "Pending C", FixedUtc, null),
            new TodoItem(4, "Pending D", FixedUtc.AddHours(4), null));

        var pending = service.ListPending();

        Assert.Equal(3, pending.Count);
        Assert.Equal(new[] { "Pending C", "Pending A", "Pending D" },
            pending.Select(t => t.Title));
        Assert.All(pending, t => Assert.False(t.IsCompleted));
    }

    [Fact]
    public void ListPending_None_ReturnsEmpty()
    {
        var (service, _) = CreateService(
            new TodoItem(1, "Done 1", FixedUtc, FixedUtc.AddMinutes(5)),
            new TodoItem(2, "Done 2", FixedUtc.AddHours(1), FixedUtc.AddHours(2)));

        var pending = service.ListPending();

        Assert.Empty(pending);
    }

    [Fact]
    public void ListCompleted_OnlyCompleted_OrderedByCreatedAt()
    {
        var (service, _) = CreateService(
            new TodoItem(1, "Pending A", FixedUtc, null),
            new TodoItem(2, "Completed B", FixedUtc.AddHours(2), FixedUtc.AddHours(3)),
            new TodoItem(3, "Completed C", FixedUtc.AddHours(1), FixedUtc.AddHours(4)),
            new TodoItem(4, "Pending D", FixedUtc.AddHours(5), null));

        var completed = service.ListCompleted();

        Assert.Equal(2, completed.Count);
        Assert.Equal(new[] { "Completed C", "Completed B" },
            completed.Select(t => t.Title));
        Assert.All(completed, t => Assert.True(t.IsCompleted));
    }

    [Fact]
    public void ListCompleted_None_ReturnsEmpty()
    {
        var (service, _) = CreateService(
            new TodoItem(1, "Open 1", FixedUtc, null),
            new TodoItem(2, "Open 2", FixedUtc.AddHours(1), null));

        var completed = service.ListCompleted();

        Assert.Empty(completed);
    }

    [Fact]
    public void Complete_UnknownIntId_ReturnsNotFound()
    {
        var (service, repo) = CreateService();

        var outcome = service.Complete(999);

        Assert.Equal(CompleteOutcome.NotFound, outcome);
        Assert.Equal(0, repo.SaveCount);
        Assert.Empty(repo.Items);
    }

    [Fact]
    public void Complete_AlreadyCompleted_NoResave()
    {
        var completedAt = FixedUtc.AddHours(3);
        var (service, repo) = CreateService(
            new TodoItem(1, "Done", FixedUtc, completedAt));

        var outcome = service.Complete(1);

        Assert.Equal(CompleteOutcome.AlreadyCompleted, outcome);
        Assert.Equal(completedAt, repo.Items[0].CompletedAt);
        Assert.Equal(0, repo.SaveCount);
    }

    [Fact]
    public void Complete_Pending_SetsUtcCompletedAtAndPersists()
    {
        var (service, repo) = CreateService(
            new TodoItem(1, "Do it", FixedUtc, null));

        var outcome = service.Complete(1);

        Assert.Equal(CompleteOutcome.Completed, outcome);
        Assert.Equal(FixedUtc, repo.Items[0].CompletedAt);
        Assert.Equal(TimeSpan.Zero, repo.Items[0].CompletedAt!.Value.Offset);
        Assert.Equal(1, repo.SaveCount);
        Assert.Contains(service.ListCompleted(), t => t.Id == 1);
    }

    private static (TodoService Service, FakeTodoRepository Repo) CreateService(
        params TodoItem[] seed)
    {
        var repo = new FakeTodoRepository(seed);
        var service = new TodoService(repo, new FakeTimeProvider(FixedUtc));
        return (service, repo);
    }

    private sealed class FakeTodoRepository : ITodoRepository
    {
        public FakeTodoRepository(IEnumerable<TodoItem> seed)
        {
            Items = seed.ToList();
        }

        public List<TodoItem> Items { get; }

        public int SaveCount { get; private set; }

        public IReadOnlyList<TodoItem> Load() => Items;

        public void Save(IReadOnlyList<TodoItem> items)
        {
            SaveCount++;
            Items.Clear();
            Items.AddRange(items);
        }
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        public FakeTimeProvider(DateTimeOffset utcNow) => UtcNow = utcNow;

        public DateTimeOffset UtcNow { get; }

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}

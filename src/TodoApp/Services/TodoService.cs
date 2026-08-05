using TodoApp.Models;
using TodoApp.Persistence;

namespace TodoApp.Services;

public sealed class TodoService : ITodoService
{
    private readonly ITodoRepository _repository;
    private readonly TimeProvider _clock;
    private readonly List<TodoItem> _items;

    public TodoService(ITodoRepository repository, TimeProvider clock)
    {
        _repository = repository;
        _clock = clock;
        _items = _repository.Load().ToList();
    }

    public TodoItem Add(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title must not be blank or whitespace.", nameof(title));
        }

        var nextId = _items.Count == 0 ? 1 : _items.Max(item => item.Id) + 1;
        var item = new TodoItem(nextId, title, _clock.GetUtcNow(), null);
        _items.Add(item);
        _repository.Save(_items);
        return item;
    }

    public IReadOnlyList<TodoItem> ListPending() =>
        _items.Where(item => !item.IsCompleted)
            .OrderBy(item => item.CreatedAt)
            .ToList();

    public IReadOnlyList<TodoItem> ListCompleted() =>
        _items.Where(item => item.IsCompleted)
            .OrderBy(item => item.CreatedAt)
            .ToList();

    public CompleteOutcome Complete(int id)
    {
        var item = _items.FirstOrDefault(candidate => candidate.Id == id);
        if (item is null)
        {
            return CompleteOutcome.NotFound;
        }

        if (item.CompletedAt is not null)
        {
            return CompleteOutcome.AlreadyCompleted;
        }

        var updated = item with { CompletedAt = _clock.GetUtcNow() };
        _items[_items.IndexOf(item)] = updated;
        _repository.Save(_items);
        return CompleteOutcome.Completed;
    }
}

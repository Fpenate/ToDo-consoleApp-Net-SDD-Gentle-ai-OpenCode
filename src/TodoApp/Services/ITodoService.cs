using TodoApp.Models;

namespace TodoApp.Services;

public enum CompleteOutcome
{
    Completed,
    AlreadyCompleted,
    NotFound,
}

public interface ITodoService
{
    TodoItem Add(string title);
    IReadOnlyList<TodoItem> ListPending();
    IReadOnlyList<TodoItem> ListCompleted();
    CompleteOutcome Complete(Guid id);
}

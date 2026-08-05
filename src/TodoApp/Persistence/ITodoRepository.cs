using TodoApp.Models;

namespace TodoApp.Persistence;

public interface ITodoRepository
{
    IReadOnlyList<TodoItem> Load();
    void Save(IReadOnlyList<TodoItem> items);
}

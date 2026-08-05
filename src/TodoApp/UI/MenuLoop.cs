using TodoApp.Services;

namespace TodoApp.UI;

public sealed class MenuLoop
{
    private readonly ITodoService _service;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public MenuLoop(ITodoService service, TextReader input, TextWriter output)
    {
        _service = service;
        _input = input;
        _output = output;
    }

    public void Run()
    {
        while (true)
        {
            DisplayMenu();
            switch (_input.ReadLine())
            {
                case "1":
                    AddTask();
                    break;
                case "2":
                    ListPendingTasks();
                    break;
                case "3":
                    ListCompletedTasks();
                    break;
                case "4":
                    CompleteTask();
                    break;
                case "0":
                case null: // EOF — terminate cleanly instead of crashing
                    return;
                default:
                    _output.WriteLine("Invalid option.");
                    break;
            }
        }
    }

    private void AddTask()
    {
        while (true)
        {
            _output.WriteLine("Title:");
            var title = _input.ReadLine();
            if (title is null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                _output.WriteLine("Title must not be blank.");
                continue;
            }

            var item = _service.Add(title);
            _output.WriteLine($"Added: {item.Title}");
            return;
        }
    }

    private void ListPendingTasks()
    {
        var pending = _service.ListPending();
        if (pending.Count == 0)
        {
            _output.WriteLine("No pending tasks.");
            return;
        }

        foreach (var item in pending)
        {
            _output.WriteLine($"[ ] {ShortId(item.Id)} {item.Title}");
        }
    }

    private void ListCompletedTasks()
    {
        var completed = _service.ListCompleted();
        if (completed.Count == 0)
        {
            _output.WriteLine("No completed tasks.");
            return;
        }

        foreach (var item in completed)
        {
            _output.WriteLine($"[x] {ShortId(item.Id)} {item.Title}");
        }
    }

    private static string ShortId(Guid id) => id.ToString("N")[..8];

    private void CompleteTask()
    {
        while (true)
        {
            _output.WriteLine("Task Id:");
            var line = _input.ReadLine();
            if (line is null)
            {
                return;
            }

            if (!Guid.TryParse(line, out var id))
            {
                _output.WriteLine("Invalid task Id.");
                continue;
            }

            _output.WriteLine(_service.Complete(id) switch
            {
                CompleteOutcome.Completed => "Task completed.",
                CompleteOutcome.AlreadyCompleted => "Task is already completed.",
                _ => "Task not found.",
            });
            return;
        }
    }

    private void DisplayMenu()
    {
        _output.WriteLine("ToDoApp");
        _output.WriteLine("1. Add task");
        _output.WriteLine("2. List pending tasks");
        _output.WriteLine("3. List completed tasks");
        _output.WriteLine("4. Complete task");
        _output.WriteLine("0. Exit");
    }
}

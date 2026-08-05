using TodoApp.Persistence;
using TodoApp.Services;
using TodoApp.UI;

var repository = new JsonTodoRepository();
var service = new TodoService(repository, TimeProvider.System);
var loop = new MenuLoop(service, Console.In, Console.Out);
loop.Run();

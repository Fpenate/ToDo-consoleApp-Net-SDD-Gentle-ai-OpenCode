# ToDo Console App

A .NET 10 console application that manages a todo list with JSON persistence. Built as a learning project following **SDD (Spec-Driven Development)** with the Gentle AI + OpenCode workflow.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Run the app

```bash
dotnet run --project src/TodoApp
```

The app shows an interactive menu:

```
1. Add task
2. List pending tasks
3. List completed tasks
4. Complete a task
0. Exit
```

Tasks are persisted to `todos.json` next to the project (`src/TodoApp/todos.json`).

## Run the tests

```bash
dotnet test
```

28 tests (unit + integration) across the repository, service, and menu layers.

## Project structure

```
src/TodoApp/
  Models/TodoItem.cs              # TodoItem record (int Id, Title, CreatedAt, CompletedAt)
  Services/TodoService.cs         # Business rules: next id, complete, query lists
  Persistence/JsonTodoRepository.cs  # Atomic JSON read/write with corrupt-file quarantine
  UI/MenuLoop.cs                  # Interactive console menu
tests/TodoApp.Tests/              # xUnit test suite
openspec/                         # OpenSpec artifacts (delta specs, baseline spec)
SDD_WORKFLOW_GUIDE.md             # SDD workflow guide (Spanish) used to build this app
```

## OpenSpec artifacts

- Baseline spec: `openspec/specs/todo-app/spec.md` (7 requirements, 20 GWT scenarios)
- Archived change: `openspec/changes/archive/2026-08-05-todoapp/` (proposal, design, tasks, verify report, archive report)

## SDD workflow guide

This project was built end-to-end with the SDD pipeline (explore → propose → spec → design → tasks → apply → verify → archive). The guide that documents the full workflow is in [SDD_WORKFLOW_GUIDE.md](SDD_WORKFLOW_GUIDE.md).

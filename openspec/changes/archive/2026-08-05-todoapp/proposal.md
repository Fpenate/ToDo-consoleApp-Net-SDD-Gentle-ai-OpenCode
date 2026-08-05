# Proposal: ToDoApp — Console Task Manager (C# / .NET 10)

## Intent

Directory is EMPTY (no code, no git). Build the full menu-driven ToDoApp (features 1–6): add, list pending/completed, complete, persisted to a single `todos.json` in the project folder — crash-safe writes, strict TDD (xUnit), zero third-party deps. Layering keeps growth cheap.

## Scope

### In Scope — first slice is the FULL product
- `TodoApp.sln` + `src/TodoApp` (Exe, net10.0) + `tests/TodoApp.Tests` (xUnit)
- `TodoItem`: int Id (auto-increment 1,2,3…), Title, CreatedAt (UTC), CompletedAt? (source of truth), computed IsCompleted
- `TodoService` over `ITodoRepository`: add / list pending / list completed / complete (idempotent)
- `JsonTodoRepository`: single `todos.json`, System.Text.Json, atomic write (tmp + `File.Move` overwrite), injectable path, tolerant load
- Menu loop: injectable TextReader/TextWriter; invalid input re-prompts
- `git init` + `.gitignore` + baseline commit

### Out of Scope / Non-Goals
- TodoApp.Core library, CLI args, Spectre.Console, multi-list/priorities/due dates, concurrency, cloud sync
- Delivery only: ~350–500 lines vs 400-line budget → `auto-chain` slices (repo → service → UI) in sdd-tasks; product scope unsplit

## Product Decision — Corrupt-File Policy

On JSON parse failure: back up as `todos.json.corrupt-{timestamp}`, log warning, start empty. Rationale: app usable, no silent data loss, auditable + reversible (backup preserved).

## Capabilities

### New Capabilities
- `todo-app`: add/list/complete tasks with JSON persistence (contract for sdd-spec)

### Modified Capabilities
None — greenfield; `openspec/specs/` empty.

## Approach

Thin `Program.cs` wiring `JsonTodoRepository` → `TodoService` → `MenuLoop`; layered core in the console assembly; strict TDD via `dotnet test`.

## Affected Areas

| Area | Impact | Description |
|------|--------|-------------|
| `TodoApp.sln`, `src/TodoApp/{csproj,Program.cs}` | New | Solution + console host |
| `src/TodoApp/Models/TodoItem.cs` | New | Task model |
| `src/TodoApp/Services/{ITodoService,TodoService}.cs` | New | Business rules |
| `src/TodoApp/Persistence/{ITodoRepository,JsonTodoRepository}.cs` | New | JSON persistence |
| `src/TodoApp/UI/MenuLoop.cs` | New | Menu UI |
| `tests/TodoApp.Tests/**` | New | Unit, repo, menu tests |
| `todos.json`, `.gitignore` | New | Runtime artifact (ignored), ignore rules |

## Risks

| Risk | Likelihood | Mitigation |
|------|------------|------------|
| Corrupt file loses data | Med | Quarantine + backup retained |
| Kill mid-save truncates file | Low | Atomic rename |
| Lines exceed 400-line budget | Med | Chained PR slices (auto-chain) |
| Git gap blocks delivery | High | git init + baseline commit in first slice |
| Local/UTC timestamp confusion | Med | Enforce UTC at service boundary |

## Edge Cases

Missing/empty/corrupt file; blank title; invalid input; complete unknown/already-completed id; temp-file leftovers.

## Product Tradeoffs

Single file + atomic rename (chosen) vs per-task files; plain menu (zero deps) vs Spectre.Console; int auto-increment id (chosen) vs Guid.

## Rollback Plan

Greenfield — no prior state. Corrupt backups preserve data; delete generated files + `todos.json` to reset; chained slices independently revertible.

## Dependencies

SDK 10.0.110; template packages only (xUnit 2.9.3, Test.Sdk 17.14.1, runner 3.1.4, coverlet 6.0.4); System.Text.Json from shared framework.

## Success Criteria

- [x] `dotnet build` + `dotnet test` pass — verified: build 0 warnings/0 errors, tests 28/28 (verify-report)
- [x] All features work end-to-end via the menu — verified: 5 menu options (1/2/3/4/0) exercised end-to-end; proposal "features 1–6" was a stale exploration count resolved by design AD-4
- [x] Corrupt file → backup created, warning logged, app starts fresh — verified: quarantine test + smoke (old Guid-id file quarantined to `todos.json.corrupt-*`)
- [x] `todos.json` never committed; no `.tmp` residue after writes — verified: `.gitignore` line 3, 0 `*.tmp` residue

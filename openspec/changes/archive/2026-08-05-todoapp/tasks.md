# Tasks: ToDoApp — Console Task Manager

## Architecture Revision: Task Id is int auto-increment (replaces Guid; supersedes tasks 4.5/4.6)

Approved decision (user + maintainer): task Id switches from `Guid` to `int` auto-increment (1, 2, 3…). Rationale: single-user, single local JSON file, no delete feature → Guid's merge-safety and no-max-tracking advantages don't apply; int makes the menu UX natural (list shows `1. Buy milk`, complete by typing `1`) and eliminates prefix-completion complexity entirely. Documented gotcha: `max(Id)+1` can collide on hand-edited `todos.json` or a future delete feature — acceptable for this app. Next-id strategy: `max(Id)+1` computed on load (empty → 1), computed in the SERVICE layer (design AD-7). Old Guid-id files fail int parsing → tolerant-load quarantine (design AD-1/AD-7). **Slice 4 (tasks 4.5/4.6 — ShortId prefix feature) is OBSOLETE and removed.** The next apply batch redoes model/repo/service/menu with int.

**Int redo batch COMPLETE (2026-08-05)**: the redo tasks below (2.2, 2.3, 3.1, 3.2, 4.1, 4.2, 4.3, 4.4) were re-executed against the int contract with strict TDD (RED compile-time signature failures → GREEN) and are verified `[x]` again: model `TodoItem(int Id, ...)`, service `max(Id)+1` next-id (empty → 1) + `Complete(int)`, menu `[ ] 1 Buy milk` / `[x] 1 Buy milk` + `int.TryParse` complete. Full suite 28/28, smoke passed with numeric `"id": 1` in `todos.json`.

## Review Workload Forecast

| Field | Value |
|-------|-------|
| Estimated changed lines | ~350-500 authored |
| 400-line budget risk | Medium |
| Chained PRs recommended | Yes |
| Suggested split | PR 0 → PR 1 → PR 2 → PR 3 (baseline, repo, service, UI) |
| Delivery strategy | auto-chain |
| Chain strategy | stacked-to-main |

Decision needed before apply: No
Chained PRs recommended: Yes
Chain strategy: stacked-to-main
400-line budget risk: Medium

### Suggested Work Units

| Unit | Goal | Likely PR | Focused test command | Runtime harness | Rollback boundary |
|------|------|-----------|----------------------|-----------------|-------------------|
| 0 | git init, .gitignore | PR 0 | `dotnet build` | N/A — no behavior yet | `rm -rf .git .gitignore TodoApp.sln src tests` |
| 1 | TodoItem, ITodoRepository, JsonTodoRepository | PR 1 | `dotnet test --filter RepositoryTests` | N/A — temp-dir unit tests | delete Models/, Persistence/ + repo tests |
| 2 | ITodoService, TodoService | PR 2 | `dotnet test --filter ServiceTests` | N/A — fake-repo tests | delete Services/ + service tests |
| 3 | MenuLoop, Program.cs, menu integration | PR 3 | `dotnet test --filter MenuTests`; full `dotnet test` | `printf "1\nBuy milk\n0\n" \| dotnet run` | delete UI/, Program.cs + menu tests |

## Phase 1: Baseline & Scaffold (Slice 0)

- [x] 1.1 `git init`; `.gitignore` (`bin/`, `obj/`, `todos.json`, `.vs/`); baseline commit. Verify: `git status --porcelain` clean. Done: repo ready.
- [x] 1.2 Scaffold: `dotnet new sln -n TodoApp`; `dotnet new console -n TodoApp -o src/TodoApp --framework net10.0`; `dotnet new xunit -n TodoApp.Tests -o tests/TodoApp.Tests`; `dotnet sln add` both. Verify: `dotnet build`.

## Phase 2: Repository & Model (Slice 1)

- [x] 2.1 RED: write `tests/TodoApp.Tests/JsonTodoRepositoryTests.cs` — `Load_MissingFile_ReturnsEmpty`, `Load_EmptyFile_ReturnsEmpty`, `Load_CorruptJson_QuarantinesWarnsAndReturnsEmpty`, `SaveLoad_RoundTrip_PreservesTasks`, `Save_UsesAtomicRename_NoTmpResidue`, `DefaultPath_UsesTodosJsonInProjectFolder`. Verify: `dotnet test --filter RepositoryTests` → RED.
- [x] 2.2 GREEN: create `src/TodoApp/Models/TodoItem.cs` — sealed record `(int Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt)` + `[JsonIgnore] IsCompleted`.
- [x] 2.3 GREEN: create `src/TodoApp/Persistence/ITodoRepository.cs` (`Load`, `Save`) and `src/TodoApp/Persistence/JsonTodoRepository.cs` (path, TimeProvider, warning writer; atomic tmp + `File.Move(overwrite:true)`; quarantine `corrupt-{ts}-{Guid:N8}` on `JsonException`). Verify: `dotnet test --filter RepositoryTests` green; commit PR 1.

## Phase 3: Service (Slice 2)

- [x] 3.1 RED: write `tests/TodoApp.Tests/TodoServiceTests.cs` + `FakeTimeProvider`/`FakeTodoRepository` — `Add_ValidTitle_ReturnsTaskWithUtcCreatedAt`, `Add_FirstTask_GetsId1`, `Add_SecondTask_GetsId2`, `Add_EmptyRepository_FirstTaskGetsId1`, `Add_BlankTitle_ThrowsAndPersistsNothing`, `ListPending_OnlyPending_OrderedByCreatedAt`, `ListPending_None_ReturnsEmpty`, `ListCompleted_OnlyCompleted_OrderedByCreatedAt`, `ListCompleted_None_ReturnsEmpty`, `Complete_UnknownIntId_ReturnsNotFound`, `Complete_AlreadyCompleted_NoResave`, `Complete_Pending_SetsUtcCompletedAtAndPersists`. Verify: `dotnet test --filter ServiceTests` → RED.
- [x] 3.2 GREEN: create `src/TodoApp/Services/ITodoService.cs` (`CompleteOutcome` + `Add/ListPending/ListCompleted/Complete`) and `src/TodoApp/Services/TodoService.cs` (blank-title `ArgumentException`, UTC via `TimeProvider`, write-through `Save`, idempotent complete; `Add` computes next id as `max(Id)+1` over loaded items, empty list → 1 — per design AD-7, next-id belongs to the service layer, not the repository). Verify: `dotnet test --filter ServiceTests` green; commit PR 2.

## Phase 4: UI & Wiring (Slice 3)

- [x] 4.1 RED: write `tests/TodoApp.Tests/MenuLoopTests.cs` — `Run_AddListCompleteExit_EndToEnd` (completes by typing the NUMBER `1` at `Task Id:`), `Run_InvalidOption_ShowsErrorAndReprompts`, `Run_ExitOption0_Terminates`, `Run_DisplaysAllFiveOptions`. Verify: `dotnet test --filter MenuTests` → RED.
- [x] 4.2 GREEN: create `src/TodoApp/UI/MenuLoop.cs` (ctor `(ITodoService, TextReader, TextWriter)`; 1 Add, 2 List pending, 3 List completed, 4 Complete, 0 Exit; re-prompt on invalid; pending/completed lists show the int id before the title — `[ ] 1 Buy milk` / `[x] 1 Buy milk`, no ShortId helper needed; Complete reads the id via `int.TryParse`, invalid → `Invalid task Id.` + re-prompt). Verify: `dotnet test --filter MenuTests` green.
- [x] 4.3 GREEN: create `src/TodoApp/Program.cs` wiring repo → service → loop. Verify: `dotnet build`.
- [x] 4.4 Final: `dotnet test` green; smoke `printf "1\nBuy milk\n0\n" | dotnet run` → `todos.json` created, untracked, no `.tmp` residue; commit PR 3.

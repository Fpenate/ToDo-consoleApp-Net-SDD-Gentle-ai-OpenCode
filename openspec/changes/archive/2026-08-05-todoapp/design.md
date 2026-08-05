# Design: todoapp — Console Task Manager

## Technical Approach

Greenfield .NET 10 solution: `TodoApp.sln` binding `src/TodoApp` (Exe, net10.0) and `tests/TodoApp.Tests` (xUnit). Layered core lives inside the console assembly: `MenuLoop` (I/O only) → `TodoService` (rules) → `ITodoRepository`/`JsonTodoRepository` (persistence). Zero third-party deps — System.Text.Json ships in the shared framework. Strict TDD: each behavior lands as a RED test first; `dotnet test` gates every slice.

## Architecture Decisions

| # | Decision | Options | Choice | Rationale |
|---|----------|---------|--------|-----------|
| 1 | Quarantine name collision | ms-timestamp only; ticks+Guid; ts+Guid suffix | `todos.json.corrupt-{yyyyMMddHHmmssfff}-{Guid:N8}` | Timestamp keeps backups human-auditable; 8-hex Guid suffix makes rapid successive corrupt-load collisions impossible; non-overwrite `File.Move` ensures an existing backup is never clobbered |
| 2 | Atomic write | fixed `todos.json.tmp`; per-write unique tmp | Per-write `{dest}.{Guid:N}.tmp` in same dir, then `File.Move(tmp, dest, overwrite:true)` | Verified on this SDK (net10.0/Linux): 3-arg overload replaces atomically via same-fs rename and the tmp disappears; non-overwrite onto existing target throws `IOException` (both confirmed empirically). Same-dir temp ⇒ same-filesystem rename; Windows maps to MoveFileEx(REPLACE_EXISTING) — portable |
| 3 | Testable clock | `DateTime.UtcNow`; static clock; `System.TimeProvider` | Inject `TimeProvider` (default `TimeProvider.System`); tests use hand-rolled `FakeTimeProvider : TimeProvider` overriding `GetUtcNow()` | `TimeProvider` is the .NET 8+ clock seam; deterministic UTC tests without a package (`Microsoft.Extensions.TimeProvider.Testing` would break the zero-dep rule) |
| 4 | Menu option count | 6 features (proposal) | Exactly 5: 1 Add, 2 List pending, 3 List completed, 4 Complete, 0 Exit | Proposal's "features 1–6" is a stale exploration count; the spec (authoritative) fixes 5 options. Exit = 0 (not 5) so no option reads as a hidden feature |
| 5 | Timestamp type | `DateTime`; `DateTimeOffset` | `DateTimeOffset` (UTC via `TimeProvider.GetUtcNow()`) | Carries offset ⇒ unambiguous across STJ round-trips; `DateTime.Kind` degrades to Unspecified and invites local/UTC confusion |
| 6 | Model mutability | mutable class; record | Immutable positional `record` + `[JsonIgnore]` computed `IsCompleted` | STJ round-trips positional records via primary constructor; computed property never persisted ⇒ `CompletedAt` stays the single source of truth; `with`-expressions fit TDD purity |
| 7 | Task Id type | Guid; int auto-increment | `int` auto-increment (1, 2, 3…) | Single-user, single local JSON file, no delete feature → Guid's merge-safety and no-max-tracking advantages don't apply; int makes the menu UX natural (list shows `1. Buy milk`, complete by typing `1`) and eliminates prefix-completion complexity entirely. **Documented gotcha**: `max(Id)+1` can collide if the user hand-edits `todos.json` with a higher/lower id or a future delete feature reuses ids — acceptable for this app. Next-id strategy: `max(Id)+1` computed on load (empty list → 1). Old Guid-id `todos.json` files fail int parsing → the tolerant-load quarantine policy (AD-1) handles them: backup `todos.json.corrupt-{ts}-{Guid:N8}` + start empty. Spec says "unique Id" without type — no spec change needed |

## Data Model & JSON Format

```csharp
public sealed record TodoItem(int Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt)
{
    [JsonIgnore] public bool IsCompleted => CompletedAt is not null;
}
```

```json
{
  "id": 1,
  "title": "Buy milk",
  "createdAt": "2026-08-05T14:00:00.0000000+00:00",
  "completedAt": null
}
```

`JsonSerializerOptions`: `WriteIndented = true`, `PropertyNamingPolicy = JsonNamingPolicy.CamelCase`, STJ default ISO 8601 for `DateTimeOffset` (UTC ⇒ `+00:00`).

## Module / Class Design

- `src/TodoApp/Models/TodoItem.cs` — record above.
- `src/TodoApp/Persistence/ITodoRepository.cs` + `JsonTodoRepository.cs` — ctor `(string path, TimeProvider? clock = null, TextWriter? warningLog = null)`; default path `Path.Combine(Environment.CurrentDirectory, "todos.json")`.
- `src/TodoApp/Services/ITodoService.cs` + `TodoService.cs` — ctor `(ITodoRepository, TimeProvider)`; loads once, write-through `Save` on every mutation.
- `src/TodoApp/UI/MenuLoop.cs` — ctor `(ITodoService, TextReader input, TextWriter output)`.
- `src/TodoApp/Program.cs` — thin wiring: repo → service → loop.

```csharp
public interface ITodoRepository
{
    IReadOnlyList<TodoItem> Load();
    void Save(IReadOnlyList<TodoItem> items);
}

public enum CompleteOutcome { Completed, AlreadyCompleted, NotFound }

public interface ITodoService
{
    TodoItem Add(string title);                 // ArgumentException on blank/whitespace
    IReadOnlyList<TodoItem> ListPending();      // CreatedAt ascending
    IReadOnlyList<TodoItem> ListCompleted();    // CreatedAt ascending
    CompleteOutcome Complete(int id);           // AlreadyCompleted: no-op, no re-save
}
```

## File / Persistence Strategy

Atomic write sequence: (1) serialize list; (2) write to `{dest}.{Guid:N}.tmp` (same dir) with `FileStream.Flush(true)`; (3) `File.Move(tmp, dest, overwrite: true)`; (4) `finally`: best-effort delete leftover tmp. Load: missing → `[]`; 0 bytes → `[]`; `JsonException` → rename to `todos.json.corrupt-{yyyyMMddHHmmssfff}-{Guid:N8}` (non-overwrite) + warning to injected writer → `[]`.

## Sequence Diagrams

Startup / corrupt load:

```
Run → TodoService ctor → Load: exists? no → [] | 0 bytes → [] | parse fails → quarantine + warn → []
```

Add:

```
menu "1" + title → Add(title) → validate (blank ⇒ ArgumentException)
→ nextId = max(Id)+1 (empty → 1) → new TodoItem(nextId, title, clock.GetUtcNow(), null) → Save → atomic write
```

Complete:

```
menu "4" + number → Complete(number) → not found ⇒ NotFound | CompletedAt set ⇒ AlreadyCompleted
→ else CompletedAt = clock.GetUtcNow() → Save → atomic write
```

## Testing Strategy

| Layer | What | Approach |
|-------|------|----------|
| Unit (service) | add/list/complete rules, ordering, blank title, idempotency, unknown id | fake in-memory `ITodoRepository` + `FakeTimeProvider`; no mocking framework |
| Repo | save→load round-trip, missing/empty/corrupt, atomicity | isolated temp dir per test; assert quarantine file created + warning captured + empty list; no `.tmp` residue |
| Integration | menu add/list/complete/exit, invalid input re-prompts | `MenuLoop` with scripted `StringReader` input + `StringWriter` output |

## Threat Matrix

N/A — no routing, shell, subprocess, VCS/PR automation, executable-file classification, or process-integration boundary (app reads stdin, writes stdout, touches one JSON file).

## Migration / Rollout

None. Delivery baseline (first task slice): `git init`, `.gitignore` (`bin/`, `obj/`, `todos.json`), baseline commit. Chained PR slices: repo → service → UI, planned in sdd-tasks under `auto-chain`.

## Open Questions

None.

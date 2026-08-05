# Exploration: todoapp — Console ToDoApp (C# / .NET 10)

## Current State

The project directory is EMPTY except `.atl/` (skill registry) and the `openspec/` bootstrap (config.yaml, empty `specs/`, empty `changes/archive/`). No source code, no solution, no git repository. This change creates the app from scratch.

Verified tooling facts (not assumptions):

- SDK `10.0.110` (also `9.0.117`); runtime `10.0.10`. `dotnet --version` → `10.0.110`.
- Templates available: `console`, `xunit`, `sln` (all `net10.0`).
- `dotnet new console` generates: `<TargetFramework>net10.0</TargetFramework>`, `ImplicitUsings` + `Nullable` enabled, top-level statements (`Program.cs` with `Console.WriteLine("Hello, World!")`).
- `dotnet new xunit` generates: `net10.0`, `xunit` 2.9.3, `Microsoft.NET.Test.Sdk` 17.14.1, `xunit.runner.visualstudio` 3.1.4, `coverlet.collector` 6.0.4.
- `System.Text.Json.dll` ships in `Microsoft.NETCore.App` 10.0.10 shared framework → NO NuGet package needed for JSON serialization.
- OpenSpec config: strict TDD enabled (`apply.tdd: true`, `test_command: dotnet test`), xUnit + coverlet coverage configured.
- Git: NOT initialized — a known gap; delivery (`auto-chain` PRs) requires `git init` before apply.

## Affected Areas

All paths below are NEW (nothing exists today):

- `TodoApp.sln` — solution binding console app + tests
- `src/TodoApp/TodoApp.csproj` — console app, `net10.0`, `OutputType Exe`
- `src/TodoApp/Program.cs` — thin bootstrap: menu loop wiring, nothing else
- `src/TodoApp/Models/TodoItem.cs` — task model
- `src/TodoApp/Services/ITodoService.cs` / `TodoService.cs` — business rules (add/list/complete)
- `src/TodoApp/Persistence/ITodoRepository.cs` / `JsonTodoRepository.cs` — JSON persistence
- `src/TodoApp/UI/MenuLoop.cs` (or `ConsoleMenu.cs`) — menu-driven UI
- `tests/TodoApp.Tests/TodoApp.Tests.csproj` — xUnit, references console project
- `tests/TodoApp.Tests/**` — unit tests (service), repository tests, menu integration test
- `todos.json` — runtime artifact, created in project folder on first save (gitignore candidate)

## Approaches

### 1. Solution & project layout

| Approach | Pros | Cons | Effort |
|----------|------|------|--------|
| A. Solution + console project + xUnit test project (`src/` + `tests/`) | Standard .NET layout; tests can reference the Exe project; matches strict TDD; scales cleanly | Slightly more ceremony than a bare project | Low |
| B. Single console project, no tests | Minimal | Violates strict TDD; no verification | Low |
| C. Solution + console + `TodoApp.Core` class library + tests | Cleanest separation (domain decoupled from host) | 3 projects for ~400 lines is over-engineering; more ceremony | Medium |

**Recommendation: A.** Two projects: `src/TodoApp` (Exe) + `tests/TodoApp.Tests` (xUnit), bound in `TodoApp.sln`. Tests reference the Exe project directly — supported by modern .NET SDK. Keep the layered design (service/repository) INSIDE the console assembly so the "layered" goal is met without a third project. Scale to C only if the app grows (e.g., a second host).

### 2. Persistence: file format & strategy

| Approach | Pros | Cons | Effort |
|----------|------|------|--------|
| A. Single `todos.json`, `System.Text.Json`, atomic write (temp file + `File.Move(dest, overwrite: true)`) | Zero dependencies (shared framework); human-readable/debuggable; atomic rename prevents truncated files on crash; trivial to test | Rewrite-whole-file cost is irrelevant at this scale; single-file = single point of failure if corrupted | Low |
| B. Directory of per-task JSON files | Each task isolated | Many more I/O ops, more failure modes (partial listings), harder to reason about atomicity, no benefit at this scale | Medium |
| C. SQLite / EF Core | Real DB semantics, queries | Native dependency, heavy for a menu-driven console app, contradicts "JSON file" requirement | High |

**Recommendation: A**, with these specifics:

- **Location**: default `Path.Combine(Environment.CurrentDirectory, "todos.json")` — with `dotnet run` the CWD is the project folder, satisfying "JSON file in the project folder". Path MUST be injectable (constructor param) so tests write to isolated temp dirs.
- **Atomic write**: serialize to `todos.json.tmp`, then `File.Move(tmp, dest, overwrite: true)` — atomic rename on the same filesystem (Linux/macOS/Windows), works whether dest exists or not. `File.Replace` requires an existing dest; `File.Move(overwrite)` is the portable choice.
- **Write-through**: load once at startup, save on every mutation. Simple and safe for a single-user console app (no real concurrency).
- **Edge cases**:
  - Missing file → treat as empty list (first run).
  - Empty file (0 bytes) → guard BEFORE `JsonSerializer.Deserialize` (STJ throws on empty string) → empty list.
  - Corrupt/invalid JSON → policy decision: on `JsonException`, back up the corrupt file (`todos.json.corrupt-{timestamp}`) and start with an empty list, logging a warning — avoids silent data loss AND avoids crashing the menu. Carry this into the proposal/design as an explicit decision.
- **Format**: `WriteIndented = true`; camelCase property naming (`JsonNamingPolicy.CamelCase`) for conventional JSON; UTC timestamps round-tripped by STJ as ISO 8601.

### 3. Task model

`TodoItem`: `Id` (Guid), `Title` (string, required), `CreatedAt` (DateTimeOffset), `CompletedAt` (DateTimeOffset?, null = pending), `IsCompleted` (computed: `CompletedAt.HasValue`, `[JsonIgnore]` — CompletedAt is the single source of truth; avoids inconsistent state).

- **Id**: Guid vs int auto-increment. Guid = no load-time max-id tracking, unique across file merges, no state to corrupt. **Recommend Guid.**
- **Immutability**: record with `with` expressions suits TDD purity and STJ; a plain mutable class is equally idiomatic here. Left to design phase — lean record.
- **Validation**: service rejects null/whitespace Title on Add; Complete is idempotent (setting CompletedAt when already set is a no-op or a defined behavior).

### 4. Console menu UX & input handling

| Approach | Pros | Cons | Effort |
|----------|------|------|--------|
| A. Plain loop: print menu → `ReadLine` → `int.TryParse` → dispatch; re-prompt on invalid input; injectable `TextReader`/`TextWriter` (default `Console.In`/`Out`) | No dependencies; fully testable by feeding scripted input / capturing output; matches "menu-driven UI" | Basic UX (no colors/panels) | Low |
| B. Spectre.Console TUI | Pretty tables/colors | Extra NuGet dep; UI harder to unit test; overkill for a learning project | Medium |
| C. CLI args / commands | — | Contradicts "console menu-driven UI" requirement | — |

**Recommendation: A.** Menu: 1) Add task, 2) List pending, 3) List completed, 4) Complete a task, 5) Save & exit (or 0 = exit; saving is automatic write-through anyway — decide exact numbering in design). Invalid option → print message + re-draw menu, never crash. Title input loop rejects blank input with a re-prompt. **Keep Program.cs thin**: instantiate `JsonTodoRepository` → `TodoService` → `MenuLoop`, run loop. All behavior lives in the service (unit-testable); the menu loop only translates input/output.

### 5. Testing strategy (strict TDD, `dotnet test`)

- **Unit (service)**: `TodoService` against an in-memory fake `ITodoRepository` (no I/O, no mock framework — hand-rolled fake): add valid/invalid title, list pending/completed, complete existing/unknown/already-completed, ordering (e.g., by `CreatedAt`).
- **Repository (integration-ish)**: `JsonTodoRepository` against a unique temp dir per test (`Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())`): save→load round-trip, missing file, empty file, corrupt file (backup policy), atomic temp file behavior.
- **End-to-end**: add + complete against a real temp file, reload from disk, assert persisted state matches.
- **Menu loop (optional integration)**: swap injected `TextReader`/`StringWriter`, feed scripted input, assert output/state transitions.
- **Isolation**: every test uses its own temp directory; no shared state. Dependencies: only the template's packages (xunit, Test.Sdk, runner, coverlet) + project reference. No mocking framework needed.

### 6. Git gap

Directory is NOT a git repo and no `.gitignore` exists. `auto-chain` delivery needs git before any PR. Apply phase (or a pre-apply step) must `git init` + create `.gitignore` (ignore `bin/`, `obj/`, `todos.json`, `.vs/`) + baseline commit BEFORE the first slice. `todos.json` must NOT be committed — it's a runtime artifact in the project folder.

## Recommendation

Build a two-project solution (`src/TodoApp` console + `tests/TodoApp.Tests` xUnit) with a thin `Program.cs` and a layered core inside the console assembly: `TodoService` (business rules) over an `ITodoRepository` interface implemented by `JsonTodoRepository` (single `todos.json`, System.Text.Json, atomic temp-file+move writes, injectable path, tolerant load for missing/empty/corrupt files). `TodoItem` = Guid id + Title + CreatedAt + CompletedAt (+ computed IsCompleted). Menu loop = dependency-free `Console` I/O behind an injectable `TextReader`/`TextWriter` so it is testable. Strict TDD from the start: service tests via in-memory fake repo, repository tests via isolated temp dirs.

Rationale: zero third-party dependencies (System.Text.Json is in the shared framework), smallest structure that satisfies the features AND strict TDD, testable seam (repository interface) without a mocking framework, and an atomic write strategy that survives crashes despite a single-file store.

## Risks

- **Corrupt-file policy** is a product decision (start fresh + backup vs fail loudly) — must be confirmed in proposal/spec; silent data loss is the failure mode to avoid.
- **Single JSON file** is a single point of failure if the app is killed mid-save — mitigated by atomic rename, but not journaling.
- **Git gap**: no repo, no .gitignore; delivery cannot start without `git init` + baseline commit. `todos.json` must be gitignored, or it will pollute PRs.
- **Review budget**: full feature (app + tests) is roughly 350–500 authored lines — **400-line budget risk: Medium**; `sdd-tasks` should plan chained/stacked PR slices (e.g., repo → service → UI) under `auto-chain`.
- **Menu UX expectations**: user may want colors/niceties later; plain loop is deliberate to keep zero deps — note as an evolution path (Spectre.Console), not a gap.
- **DateTime semantics**: store UTC; mixing local/UTC timestamps would produce confusing ordering — enforce UTC at the service boundary.

## Ready for Proposal

Yes. The orchestrator should tell the user: exploration confirmed an empty .NET 10 workspace; recommended approach is a 2-project solution with a layered service/repository core, single-file JSON persistence with atomic writes and a tolerant load policy, zero third-party dependencies, and strict TDD. One open product question for the proposal: corrupt-file behavior (quarantine+start fresh recommended). Next phase: `sdd-propose`.

# Apply Progress: todoapp — Slices 0–4 (Baseline & Scaffold, Repository & Model, Service, UI & Wiring, Show Task IDs in Lists)

**Change**: todoapp
**Slice**: 4 — Show Task IDs in Lists (task 4.5) — cumulative, includes Slices 0–3. **ALL implementation tasks complete — ready for verify.**
**Mode**: Strict TDD (active) — RED-GREEN cycles executed for every behavioral task
**Date**: 2026-08-05
**Commit SHAs**: baseline `084d070`, scaffold `1dd710b`, PR1 work unit `9533e58`, PR2 work unit `0071378`, PR3 work unit `96ffa32`, slice 4 work unit `efce08e` (all on `main`)

---

# PART A — Slice 4 (current slice, Show Task IDs in Lists)

## Completed Tasks (this slice)

- [x] 4.5 RED→GREEN: `tests/TodoApp.Tests/MenuLoopTests.cs` — 2 new tests (`Run_ListPending_ShowsIdPrefix`, `Run_ListCompleted_ShowsIdPrefix`) + `Run_AddListCompleteExit_EndToEnd` updated to the new format (`[ ] {id8} Existing task`, `[x] {id8} Existing task`, and the runtime-generated "Buy milk" line asserted via `Assert.Matches(@"\[ \] [0-9a-f]{8} Buy milk")`). Verify RED: `dotnet test --filter MenuTests` → 3 failed / 5 passed (failures: `Assert.Contains() Failure: Sub-string not found ... Not found: "[ ] {id8} ..."` — current output has no Id). GREEN: `src/TodoApp/UI/MenuLoop.cs` — shared `private static string ShortId(Guid id) => id.ToString("N")[..8]`; list lines now `[ ] {id8} {title}` / `[x] {id8} {title}`. Verify GREEN: `dotnet test --filter MenuTests` 8/8; full `dotnet test` 25/25 (6 repo + 11 service + 8 menu). Smoke: `printf "1\nBuy milk\n2\n0\n" | dotnet run --project src/TodoApp` → `[ ] 3f7b68a5 Buy milk`; full-flow smoke (list → complete with the displayed Id → list completed) → `Task completed.` + `[x] 3f7b68a5 Buy milk`; `todos.json` recreated, ignored (`.gitignore:3`), 0 `.tmp` residue; commit work unit `efce08e`.

## Files Created / Modified (this slice)

| File | Action | What Was Done |
|------|--------|---------------|
| `src/TodoApp/UI/MenuLoop.cs` | Modified | `ListPendingTasks` / `ListCompletedTasks` now emit `[ ] {ShortId(item.Id)} {item.Title}` / `[x] {ShortId(item.Id)} {item.Title}`. New private static `ShortId(Guid) => id.ToString("N")[..8]` (first 8 hex chars of the Guid, per user decision). Presentation-only change — `TodoItem`, `TodoService`, `JsonTodoRepository`, and the JSON format untouched. |
| `tests/TodoApp.Tests/MenuLoopTests.cs` | Modified | +2 tests asserting Id-prefix presence in both lists; end-to-end test updated from old format (`[ ] Title`) to new format (`[ ] {id8} Title`). Assertions strengthened, not weakened: the end-to-end test now also asserts the exact 8-hex prefix of the seeded task and the shape of the runtime-generated line. |

## TDD Cycle Evidence (strict TDD)

| Task | Test File | Layer | Safety Net | RED | GREEN | TRIANGULATE | REFACTOR |
|------|-----------|-------|------------|-----|-------|-------------|----------|
| 4.5 | `MenuLoopTests.cs` | Integration (menu over real service; scripted StringReader/StringWriter) | ✅ 6/6 `--filter MenuTests` baseline GREEN (pre-edit) | ✅ Written first → 3 failed / 5 passed: `Run_ListPending_ShowsIdPrefix` (`Not found: "[ ] 66b67eb1 Buy milk"`), `Run_ListCompleted_ShowsIdPrefix` (`"[x] 6d2ee3c0 Buy milk"`), `Run_AddListCompleteExit_EndToEnd` (`"[ ] 72e1cac7 Existing task"`) — production output had no Id | ✅ `dotnet test --filter MenuTests` → 8 passed, 0 failed, 0 skipped (71 ms) | ✅ 2 code paths — pending `[ ]` (seed without CompletedAt) and completed `[x]` (seed with CompletedAt set); end-to-end covers both plus runtime-generated-id shape via `Assert.Matches(@"\[ \] [0-9a-f]{8} Buy milk")` | ✅ `ShortId` helper extracted (single source for both lists); final run 8/8; full suite 25/25 |

**Test-side changes during cycle (deliberate, documented)**: `Run_AddListCompleteExit_EndToEnd` previously asserted the old format (`[ ] Existing task`). Updated to the new contract (`[ ] {id8} Existing task`, `[x] {id8} Existing task`) — REQUIRED because the display format changed; assertions strengthened (exact prefix + regex shape), never weakened.

## Work Unit Evidence (all modes)

| Evidence | Required value |
|---|---|
| Focused test command and exact result | `dotnet test --filter MenuTests` → GREEN: `Correctas! - Con error: 0, Superado: 8, Omitido: 0, Total: 8` (TodoApp.Tests.dll, 71 ms). RED for the same filter: `Con error: 3, Superado: 5, Omitido: 0, Total: 8` — three `Assert.Contains() Failure: Sub-string not found` failures, all Id-prefix assertions (`"[ ] 66b67eb1 Buy milk"`, `"[x] 6d2ee3c0 Buy milk"`, `"[ ] 72e1cac7 Existing task"`). |
| Runtime harness command/scenario and exact result | `printf "1\nBuy milk\n2\n0\n" \| dotnet run --project src/TodoApp` → `Added: Buy milk` then `[ ] 3f7b68a5 Buy milk`, exit code 0. Full-flow: `printf "2\n4\n{full-guid}\n3\n0\n"` → `[ ] 3f7b68a5 Buy milk` → `Task completed.` → `[x] 3f7b68a5 Buy milk`, exit 0. `todos.json` recreated with UTC (`+00:00`) timestamps; `git check-ignore -v todos.json` → `.gitignore:3:todos.json` (never committed); `find . -name "*.tmp" -not -path "./.git/*"` → 0 files. |
| Rollback boundary | Revert this slice without touching Slices 0–3 or openspec/: restore `MenuLoop.cs` lines to `[ ] {title}` / `[x] {title}` (drop `ShortId`), revert `MenuLoopTests.cs` assertions to old format and remove the 2 new tests. Atomic git: `git revert efce08e` or reset to `96ffa32` (PR 3) — repo still builds and all 23 pre-slice-4 tests pass. |

## Work-Unit Commits (main branch, conventional, no AI attribution)

| Work unit | Commit | Message | Contents |
|-----------|--------|---------|----------|
| 5 — show task IDs in lists | `efce08e` | `feat(ui): show short task id in pending and completed lists` | `MenuLoop.cs`, `MenuLoopTests.cs` (2 files, +37/−5 = 42 changed lines) |

42 changed lines — well under the 400-line review budget. Tests shipped in the same commit as the behavior they verify (work-unit-commits rule). Slice committed as its own work unit on top of PR 3 (`96ffa32`); can ride with PR 3 or open as PR 4 once a remote exists.

## Verification Evidence

- RED: `dotnet test --filter MenuTests` → `Con error: 3, Superado: 5, Omitido: 0, Total: 8` — failures `Run_ListPending_ShowsIdPrefix`, `Run_ListCompleted_ShowsIdPrefix`, `Run_AddListCompleteExit_EndToEnd`, each `Assert.Contains() Failure: Sub-string not found` (production output had no Id prefix).
- GREEN: `dotnet test --filter MenuTests` → `Superado: 8, Con error: 0, Total: 8`.
- Full suite: `dotnet test` → `Superado: 25, Con error: 0, Total: 25` (6 repo + 11 service + 8 menu).
- Smoke: `printf "1\nBuy milk\n2\n0\n" | dotnet run --project src/TodoApp` → exit 0, pending list shows `[ ] 3f7b68a5 Buy milk` (8-hex Id prefix before the title).
- Full-flow smoke: list → complete with the displayed Id → completed list → `[x] 3f7b68a5 Buy milk`, exit 0.
- `todos.json` recreated (UTC `+00:00` timestamps), ignored (`.gitignore:3`), no `.tmp` residue (0 files).
- `git status --porcelain` after commit → only `src/TodoApp/UI/MenuLoop.cs` + `tests/TodoApp.Tests/MenuLoopTests.cs` (this commit) and OpenSpec tracking artifacts (intentionally uncommitted, per Slice 0 convention).

## Deviations from Design

None from the approved user decision — display format `[ ] {id8} {title}` / `[x] {id8} {title}` implemented as proposed (`ShortId` = first 8 hex chars of `Guid.ToString("N")`). Note (not a deviation): the 8-char prefix is display-only; `CompleteTask` still resolves via `Guid.TryParse` on the FULL Guid (behavior unchanged). The displayed prefix alone is NOT accepted by "Task Id:" — see Issues Found.

## Issues Found

- **Carried risk (product finding partially closed)**: the lists now DISPLAY the Id, but `CompleteTask` still requires the FULL 32-hex Guid — typing only the displayed 8-char prefix (`3f7b68a5`) yields `Invalid task Id.`. The complete flow is usable again (the user can read the full Id from `todos.json`, or the prefix identifies the task), but prefix-input completion is NOT supported. Recommended follow-up slice: accept an 8-hex prefix match in `CompleteTask` (resolve against `ListPending()`/`ListCompleted()`), with its own RED test. Out of scope for 4.5 per the approved task text (presentation change only).

## Status: ALL IMPLEMENTATION TASKS COMPLETE — READY FOR VERIFY

All 11 tasks (1.1–1.2, 2.1–2.3, 3.1–3.2, 4.1–4.4, 4.5) are `[x]` in `tasks.md`. Full suite 25/25, build clean, smoke passed with the Id prefix visible, slice 4 committed locally (`efce08e`).

## PR Readiness (delivery note)

No git remote is configured in this environment. Slice 4 work unit is committed locally on `main` (on top of `96ffa32`); it can ride with PR 3 (UI & wiring) or be promoted to its own PR 4 (`stacked-to-main`) once a remote exists. No `gh pr create` or remote operations attempted — local commit only. OpenSpec tracking artifacts (`apply-progress.md`, `tasks.md` checkboxes, `state.yaml`) intentionally left uncommitted for the orchestrator delivery decision.

---

# PART B — Prior Slice 3 (UI & Wiring, merged — do not lose)

## Completed Tasks (Slice 3)

- [x] 4.1 RED: `tests/TodoApp.Tests/MenuLoopTests.cs` (class `MenuTests` — see Deviations #1) — 6 tests: the 4 mandated (`Run_AddListCompleteExit_EndToEnd`, `Run_InvalidOption_ShowsErrorAndReprompts`, `Run_ExitOption0_Terminates`, `Run_DisplaysAllFiveOptions`) + 2 triangulation (`Run_BlankTitle_ShowsErrorAndReprompts`, `Run_InvalidTaskId_ShowsErrorAndReprompts`). Verify: `dotnet test --filter MenuTests` → RED (CS0234: namespace `UI` does not exist; CS0246: `MenuLoop` not found).
- [x] 4.2 GREEN: `src/TodoApp/UI/MenuLoop.cs` — ctor `(ITodoService, TextReader, TextWriter)`; options EXACTLY 1 Add, 2 List pending, 3 List completed, 4 Complete, 0 Exit (design AD-4); invalid option → `Invalid option.` + menu re-display (never crashes); blank title → `Title must not be blank.` + re-prompt; invalid task Id → `Invalid task Id.` + re-prompt via `Guid.TryParse`; EOF (null read) terminates cleanly. Verify: `dotnet test --filter MenuTests` GREEN 6/6.
- [x] 4.3 GREEN: `src/TodoApp/Program.cs` rewritten as thin wiring `JsonTodoRepository` → `TodoService(repository, TimeProvider.System)` → `MenuLoop(service, Console.In, Console.Out)` → `Run()`. Verify: `dotnet build TodoApp.sln` → 0 warnings, 0 errors.
- [x] 4.4 Final: full `dotnet test` GREEN 23/23 (6 repo + 11 service + 6 menu; template `UnitTest1.cs` REMOVED, suite re-verified); smoke `printf "1\nBuy milk\n0\n" | dotnet run` → exit 0, `todos.json` created in project folder (UTC `+00:00` timestamp), ignored by `.gitignore:3` (never committed), no `.tmp` residue (0 files); commit PR 3 `96ffa32`.

## Files Created / Modified (Slice 3)

| File | Action | What Was Done |
|------|--------|---------------|
| `tests/TodoApp.Tests/MenuLoopTests.cs` | Created | 6 tests (4 mandated + 2 triangulation). Class `MenuTests` so bare `--filter MenuTests` matches the FQN (vstest substrings the FQN; `MenuLoopTests` would NOT contain `MenuTests`). Uses REAL `TodoService` over nested in-memory `FakeTodoRepository` + `FakeTimeProvider` (fixed UTC instant `2026-08-05T14:00:00+00:00`) — no mocking framework; the menu is tested as the I/O translation layer over real service behavior. |
| `src/TodoApp/UI/MenuLoop.cs` | Created | Sealed `MenuLoop`; ctor `(ITodoService, TextReader, TextWriter)`; `Run()` loop displays menu (`ToDoApp` + `1. Add task` / `2. List pending tasks` / `3. List completed tasks` / `4. Complete task` / `0. Exit`) and dispatches; `AddTask` prompts `Title:`, rejects blank with `Title must not be blank.` + re-prompt, prints `Added: {title}`; `ListPendingTasks` prints `[ ] {title}` per task or `No pending tasks.`; `ListCompletedTasks` prints `[x] {title}` per task or `No completed tasks.`; `CompleteTask` prompts `Task Id:`, `Guid.TryParse` → `Invalid task Id.` + re-prompt, then `Task completed.` / `Task is already completed.` / `Task not found.` per `CompleteOutcome`; `case null` (EOF) returns cleanly from every loop — never crashes. |
| `src/TodoApp/Program.cs` | Rewritten | Template hello-world → thin wiring: `JsonTodoRepository` (default `todos.json` path) → `TodoService(TimeProvider.System)` → `MenuLoop(Console.In, Console.Out)` → `Run()`. |
| `tests/TodoApp.Tests/UnitTest1.cs` | Deleted | Empty template placeholder (no assertions) removed per the design note — final suite has no meaningless test; suite re-verified 23/23 after removal. |

## TDD Cycle Evidence (Slice 3)

| Task | Test File | Layer | Safety Net | RED | GREEN | TRIANGULATE | REFACTOR |
|------|-----------|-------|------------|-----|-------|-------------|----------|
| 4.1 | `MenuLoopTests.cs` | Integration (menu over real service; scripted StringReader/StringWriter) | ✅ 18/18 full suite baseline (6 repo + 11 service + 1 template) | ✅ Written first → `dotnet test --filter MenuTests` RED: CS0234 (`TodoApp.UI` not found) + CS0246 (`MenuLoop` not found); build failed, 0 tests ran | ✅ 6/6 passed (see 4.2) | ✅ 6 cases across spec requirements — Menu-Driven UI: all 5 options displayed (`Run_DisplaysAllFiveOptions`), exit terminates (`Run_ExitOption0_Terminates`, asserts NO `Invalid option.`), invalid option re-prompts (`Run_InvalidOption_ShowsErrorAndReprompts`, counts `0. Exit` ≥ 2); Add: blank title error + re-prompt then success (`Run_BlankTitle_ShowsErrorAndReprompts`); Complete: invalid id error + re-prompt then unknown-id `Task not found.` (`Run_InvalidTaskId_ShowsErrorAndReprompts`); end-to-end add → list pending → complete → list completed → exit over real `TodoService` (`Run_AddListCompleteExit_EndToEnd`) | ✅ Option labels shared as literal contract between tests and implementation; `switch` expression for outcome mapping; EOF `case null` handled once per loop |
| 4.2 | `MenuLoopTests.cs` | Integration | N/A (new file) | ✅ (from 4.1) | ✅ `dotnet test --filter MenuTests` → 6 passed, 0 failed, 0 skipped (104 ms) | ✅ See 4.1 row — every assertion drives real `MenuLoop` + `TodoService` logic | ✅ Clean — final run 6/6; full suite 23/23 |
| 4.3 | N/A (build gate) | N/A | N/A (existing code) | ➖ No new behavior — Program.cs is wiring only | ✅ `dotnet build TodoApp.sln` → 0 warnings, 0 errors | ➖ Single path (repo→service→loop) | ➖ None needed (5-line wiring) |
| 4.4 | full suite + smoke | E2E | ✅ (from 4.1) | ➖ No new behavior — verification slice | ✅ `dotnet test` → 23/23; smoke `printf "1\nBuy milk\n0\n" | dotnet run` → exit 0, task persisted | ➖ Single smoke scenario per task text | ➖ None needed |

**Test-side fixes during cycle**: None. All 6 tests compiled and passed on first run after GREEN.

## Work Unit Evidence (Slice 3)

| Evidence | Required value |
|---|---|
| Focused test command and exact result | `dotnet test --filter MenuTests` → GREEN: `Correctas! - Con error: 0, Superado: 6, Omitido: 0, Total: 6` (TodoApp.Tests.dll, 104 ms). RED for the same filter: `error CS0234: 'UI' no existe en el espacio de nombres 'TodoApp'` + `error CS0246: 'MenuLoop' no se encontró` (build failed, 0 tests ran). |
| Runtime harness command/scenario and exact result | `printf "1\nBuy milk\n0\n" | dotnet run --project src/TodoApp` → menu displayed, `Added: Buy milk`, exit code 0; `todos.json` created at repo root with the task (`"createdAt": "2026-08-05T20:45:49.6382713+00:00"` — UTC per spec); `git check-ignore -v todos.json` → `.gitignore:3:todos.json` (never committed); `find . -name "*.tmp" -not -path "./.git/*"` → 0 files (no tmp residue). |
| Rollback boundary | Per tasks.md work-unit table: delete `src/TodoApp/UI/`, restore template `src/TodoApp/Program.cs`, delete `tests/TodoApp.Tests/MenuLoopTests.cs`, restore `UnitTest1.cs` → removes this slice without touching `openspec/`, `Models/`, `Persistence/`, or `Services/`. Atomic git: drop `96ffa32` → back to PR 2 state (`0071378`). |

## Work-Unit Commits (Slice 3)

| Work unit | Commit | Message | Contents |
|-----------|--------|---------|----------|
| 4 — UI & wiring | `96ffa32` | `feat(ui): add menu loop and wire Program entry point` | `MenuLoop.cs`, `MenuLoopTests.cs`, `Program.cs` (rewrite), `UnitTest1.cs` (deleted) — 4 files, +277/−12 = 289 changed lines |

289 changed lines — well under the 400-line review budget. Tests shipped in the same commit as the behavior they verify (work-unit-commits rule). Cumulative per-slice line counts: PR 0 `084d070`+`1dd710b`, PR 1 `9533e58` (264), PR 2 `0071378` (260), PR 3 `96ffa32` (289), slice 4 `efce08e` (42) — every slice within budget.

## Verification Evidence (Slice 3)

- RED: `dotnet test --filter MenuTests` → build failed, `CS0234: El tipo o el nombre del espacio de nombres 'UI' no existe en el espacio de nombres 'TodoApp'` + `CS0246: El nombre del tipo o del espacio de nombres 'MenuLoop' no se encontró`.
- GREEN: `dotnet test --filter MenuTests` → `Superado: 6, Con error: 0, Total: 6`.
- Full suite: `dotnet test` → `Superado: 23, Con error: 0, Total: 23` (6 repo + 11 service + 6 menu; template UnitTest1 removed).
- Build: `dotnet build TodoApp.sln` → 0 warnings, 0 errors.
- Smoke: `printf "1\nBuy milk\n0\n" | dotnet run --project src/TodoApp` → exit 0; `todos.json` created at repo root, ignored (`.gitignore:3`), single task with UTC `+00:00` timestamp; no `.tmp` residue.
- `git status --porcelain` after commit → only OpenSpec tracking artifacts modified (intentionally uncommitted, per Slice 0 convention).

## Deviations from Design (Slice 3)

1. **Test class name `MenuTests` (file stays `MenuLoopTests.cs`)**: task 4.1 names the FILE `MenuLoopTests.cs` while the verify gate is `dotnet test --filter MenuTests`. vstest's bare-string filter substrings the fully-qualified name, so a class named `MenuLoopTests` would NOT match `MenuTests` (FQN `TodoApp.Tests.MenuLoopTests.*` contains no contiguous `MenuTests`). Named the class `MenuTests` inside `MenuLoopTests.cs` so the mandated filter runs exactly these tests (verified: filter ran 6/6). No behavior change.
2. **`UnitTest1.cs` removed** (design note sanctioned): template placeholder test (no assertions) deleted so the final suite has no meaningless test; suite re-verified 23/23 after removal.
3. **EOF handling**: `case null` terminates `Run()` (and the Add/Complete re-prompt loops) cleanly — required by the "never crashes" guarantee when stdin ends mid-flow (e.g., `printf "1\n" | dotnet run`). Design didn't specify EOF behavior; this is the minimal safe choice.
4. **Menu option labels**: design AD-4 fixes the option NUMBERING (1/2/3/4/0, Exit = 0 not 5); labels were defined by the tests first (`1. Add task`, `2. List pending tasks`, `3. List completed tasks`, `4. Complete task`, `0. Exit`) — tests define the contract, implementation matches.

## Issues Found (Slice 3)

- None new. Previously carried items resolved: template `UnitTest1.cs` removed (this slice); menu integration now covered. The corrupt-file quarantine UX path remains covered at repo level (Slice 1) — the menu simply starts with an empty list after the repository's warning, per design.

---

# PART C — Prior Slice 2 (Service, merged — do not lose)

## Completed Tasks (Slice 2)

- [x] 3.1 RED: `tests/TodoApp.Tests/TodoServiceTests.cs` + nested fakes (`FakeTimeProvider : TimeProvider` overriding `GetUtcNow()`; in-memory `FakeTodoRepository : ITodoRepository` with save counter) — 9 behaviors (11 cases; blank-title theory ×3): `Add_ValidTitle_ReturnsTaskWithUtcCreatedAt`, `Add_BlankTitle_ThrowsAndPersistsNothing`, `ListPending_OnlyPending_OrderedByCreatedAt`, `ListPending_None_ReturnsEmpty`, `ListCompleted_OnlyCompleted_OrderedByCreatedAt`, `ListCompleted_None_ReturnsEmpty`, `Complete_UnknownId_ReturnsNotFound`, `Complete_AlreadyCompleted_NoResave`, `Complete_Pending_SetsUtcCompletedAtAndPersists`. Verify: `dotnet test --filter ServiceTests` → RED (CS0234: namespace `Services` does not exist; CS0246: `TodoService` not found).
- [x] 3.2 GREEN: `src/TodoApp/Services/ITodoService.cs` (`CompleteOutcome` enum `{ Completed, AlreadyCompleted, NotFound }` + `Add/ListPending/ListCompleted/Complete`) and `src/TodoApp/Services/TodoService.cs` (ctor `(ITodoRepository, TimeProvider)`; loads once at construction; `Add` throws `ArgumentException` on blank/whitespace title, creates `TodoItem(Guid.NewGuid(), title, clock.GetUtcNow(), null)`, write-through `Save`, returns item; `ListPending`/`ListCompleted` filter by `IsCompleted` + `OrderBy CreatedAt` ascending; `Complete` → `NotFound` unknown / `AlreadyCompleted` no-op no re-save when `CompletedAt` set / else sets `CompletedAt = clock.GetUtcNow()` + `Save` → `Completed`). Verify: `dotnet test --filter ServiceTests` GREEN 11/11; full suite 18/18; commit PR 2.

## Files Created / Modified (Slice 2)

| File | Action | What Was Done |
|------|--------|---------------|
| `src/TodoApp/Services/ITodoService.cs` | Created | `CompleteOutcome` enum (Completed, AlreadyCompleted, NotFound) + `ITodoService` contract per design.md: `TodoItem Add(string)`, `IReadOnlyList<TodoItem> ListPending()`, `ListCompleted()`, `CompleteOutcome Complete(Guid)` |
| `src/TodoApp/Services/TodoService.cs` | Created | Sealed `TodoService : ITodoService`; ctor `(ITodoRepository, TimeProvider)` loads once into a `List<TodoItem>`; `Add` validates `string.IsNullOrWhiteSpace` → `ArgumentException(paramName: "title")`, builds `TodoItem(Guid.NewGuid(), title, clock.GetUtcNow(), null)`, write-through `_repository.Save(_items)`; `ListPending`/`ListCompleted` filter by `IsCompleted` and `OrderBy(CreatedAt)` ascending; `Complete` uses `with`-expression, idempotent path skips `Save` when `CompletedAt` already set (no re-save) |
| `tests/TodoApp.Tests/TodoServiceTests.cs` | Created | 11 cases (9 behaviors; blank-title theory ×3). Nested private sealed `FakeTodoRepository` (in-memory `Items` list + `SaveCount` counter) and `FakeTimeProvider` (fixed UTC instant `2026-08-05T14:00:00+00:00`) — hand-rolled, zero mocking framework per design |

## TDD Cycle Evidence (Slice 2)

| Task | Test File | Layer | Safety Net | RED | GREEN | TRIANGULATE | REFACTOR |
|------|-----------|-------|------------|-----|-------|-------------|----------|
| 3.1 | `TodoServiceTests.cs` | Unit (service over fake repo/clock) | ✅ 7/7 full suite (6 repo + 1 template) | ✅ Written first → `dotnet test --filter ServiceTests` RED: CS0234 (`TodoApp.Services` not found) + CS0246 (`TodoService` not found); build failed, 0 tests ran | ✅ 11/11 passed (see 3.2) | ✅ 9 behaviors across 4 spec requirements — Add: valid + blank/whitespace/tab (3 theory cases, asserts `SaveCount == 0`); List pending: mixed seed (3 pending, excludes completed, ordered by CreatedAt) + all-completed empty seed; List completed: mixed seed (2 completed, ordered) + all-pending empty seed; Complete: unknown Guid, already-completed no-re-save (`SaveCount == 0`), pending sets UTC `CompletedAt` + persists (`SaveCount == 1`) | ✅ Fakes extracted as nested private sealed classes; `CreateService(params TodoItem[] seed)` helper removes setup duplication |
| 3.2 | `TodoServiceTests.cs` | Unit | N/A (new file) | ✅ (from 3.1) | ✅ `dotnet test --filter ServiceTests` → 11 passed, 0 failed, 0 skipped | ✅ See 3.1 row — every assertion drives real `TodoService` logic (filter, order, validate, idempotency) | ✅ Clean — final run 11/11; full suite 18/18; `_items[_items.IndexOf(item)]` + `with` keeps model immutable per design AD-6 |

**Test-side fixes during cycle**: None. All tests compiled and passed on first run after GREEN — no xUnit overload traps this slice (unlike Slice 1's `Assert.Single`/`Assert.Empty` message-arg issues).

## Work Unit Evidence (Slice 2)

| Evidence | Required value |
|---|---|
| Focused test command and exact result | `dotnet test --filter ServiceTests` → GREEN: `Correctas! - Con error: 0, Superado: 11, Omitido: 0, Total: 11` (TodoApp.Tests.dll, 307 ms). RED for the same filter: `error CS0234: 'Services' no existe en el espacio de nombres 'TodoApp'` + `error CS0246: 'TodoService' no se encontró` (build failed, 0 tests ran). |
| Runtime harness command/scenario and exact result | Explicit `N/A` — no runtime boundary in this slice per tasks.md work-unit table ("N/A — fake-repo tests"). Real `TodoService` logic (validate, filter, order, idempotent complete) runs against in-memory fakes; the real `JsonTodoRepository` filesystem boundary is already covered in Slice 1. Runtime smoke (`dotnet run`) is scheduled for Slice 3 (task 4.4). |
| Rollback boundary | Per tasks.md work-unit table: delete `src/TodoApp/Services/`, `tests/TodoApp.Tests/TodoServiceTests.cs` → removes this slice without touching `openspec/`, `Models/`, or `Persistence/`. Atomic git: drop `0071378` → back to PR 1 state (`9533e58`). |

## Work-Unit Commits (Slice 2)

| Work unit | Commit | Message | Contents |
|-----------|--------|---------|----------|
| 3 — service | `0071378` | `feat(service): add TodoService with add, list, and idempotent complete` | `ITodoService.cs`, `TodoService.cs`, `TodoServiceTests.cs` (3 files, +260, 0 deletions) |

260 changed lines (additions only) — well under the 400-line review budget. Tests shipped in the same commit as the behavior they verify (work-unit-commits rule).

## Verification Evidence (Slice 2)

- RED: `dotnet test --filter ServiceTests` → build failed, `CS0234: El tipo o el nombre del espacio de nombres 'Services' no existe en el espacio de nombres 'TodoApp'` + `CS0246: El nombre del tipo o del espacio de nombres 'TodoService' no se encontró` (test file referenced production code that did not exist yet).
- GREEN: `dotnet test --filter ServiceTests` → `Superado: 11, Con error: 0, Total: 11`.
- Full suite: `dotnet test` → `Superado: 18, Con error: 0, Total: 18` (7 baseline + 11 new).
- `git status --porcelain` after commit → only OpenSpec tracking artifacts modified (intentionally uncommitted, per Slice 0 convention).

## Deviations from Design (Slice 2)

None — implementation matches design.md exactly: `CompleteOutcome` enum values, ctor `(ITodoRepository, TimeProvider)`, load-once, write-through `Save` on every mutation, `ArgumentException` on blank/whitespace title, `CreatedAt` ascending ordering, idempotent `Complete` that skips re-save when `CompletedAt` is already set, UTC timestamps via `TimeProvider.GetUtcNow()` returning `DateTimeOffset` (design AD-3/AD-5).

Test design note (not a deviation): fakes live as nested private sealed classes inside `TodoServiceTests.cs`, per task 3.1 wording ("write TodoServiceTests.cs + fakes"); zero-dep rule honored — no mocking framework.

## Issues Found (Slice 2)

- None new. Carried forward (now RESOLVED in Slice 3): template `tests/TodoApp.Tests/UnitTest1.cs` (empty test, no assertions) still existed from the scaffold — removed in Slice 3 (task 4.4).

---

# PART D — Prior Slice 1 (Repository & Model, merged — do not lose)

## Completed Tasks (Slice 1)

- [x] 2.1 RED: `tests/TodoApp.Tests/JsonTodoRepositoryTests.cs` — 6 tests written first referencing non-existent `TodoApp.Models.TodoItem` / `TodoApp.Persistence.JsonTodoRepository`. Verify: `dotnet test --filter RepositoryTests` → RED (CS0234: namespaces `Models` and `Persistence` do not exist in `TodoApp`).
- [x] 2.2 GREEN: `src/TodoApp/Models/TodoItem.cs` — sealed positional record `(Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt)` + `[JsonIgnore] bool IsCompleted`.
- [x] 2.3 GREEN: `src/TodoApp/Persistence/ITodoRepository.cs` (`Load`, `Save`) + `JsonTodoRepository.cs` (injectable path/TimeProvider/warning writer; atomic tmp + `File.Move(overwrite:true)`; quarantine `corrupt-{ts}-{Guid:N8}` on `JsonException`). Verify: `dotnet test --filter RepositoryTests` → GREEN 6/6; commit PR 1.

## Files Created / Modified (Slice 1)

| File | Action | What Was Done |
|------|--------|---------------|
| `src/TodoApp/Models/TodoItem.cs` | Created | Sealed record per design AD-6; `[JsonIgnore]` computed `IsCompleted` (CompletedAt stays source of truth) |
| `src/TodoApp/Persistence/ITodoRepository.cs` | Created | Contract: `IReadOnlyList<TodoItem> Load()` + `void Save(IReadOnlyList<TodoItem> items)` |
| `src/TodoApp/Persistence/JsonTodoRepository.cs` | Created | Ctor `(string? path = null, TimeProvider? clock = null, TextWriter? warningLog = null)`; default path `Path.Combine(Environment.CurrentDirectory, "todos.json")`; `JsonSerializerOptions { WriteIndented, CamelCase }`; load: missing→`[]`, 0 bytes→`[]`, `JsonException`→quarantine+warning→`[]`; save: per-write `{dest}.{Guid:N}.tmp` + `Flush(true)` + `File.Move(tmp, dest, overwrite:true)` + finally best-effort tmp delete |
| `tests/TodoApp.Tests/JsonTodoRepositoryTests.cs` | Created | 6 tests: `Load_MissingFile_ReturnsEmpty`, `Load_EmptyFile_ReturnsEmpty`, `Load_CorruptJson_QuarantinesWarnsAndReturnsEmpty`, `SaveLoad_RoundTrip_PreservesTasks` (asserts `+00:00` UTC offset), `Save_UsesAtomicRename_NoTmpResidue`, `DefaultPath_UsesTodosJsonInProjectFolder`; isolated temp dir per test |
| `tests/TodoApp.Tests/TodoApp.Tests.csproj` | Modified | Added `<ProjectReference Include="../../src/TodoApp/TodoApp.csproj" />` — scaffold gap from Slice 0 (sln-level add only); required so RED fails on missing types, not missing reference |

## TDD Cycle Evidence (Slice 1)

| Task | Test File | Layer | Safety Net | RED | GREEN | TRIANGULATE | REFACTOR |
|------|-----------|-------|------------|-----|-------|-------------|----------|
| 2.1 | `JsonTodoRepositoryTests.cs` | Unit (repo, temp-dir integration) | ✅ 1/1 (UnitTest1 template, pre-existing) | ✅ Written first → `dotnet test --filter RepositoryTests` RED: CS0234 (`TodoApp.Models`, `TodoApp.Persistence` not found) | ✅ 6/6 passed (see 2.2/2.3) | ✅ 6 distinct behaviors — Load: missing/empty/corrupt (3 paths); Save: round-trip w/ pending+completed, atomicity, default path | ✅ Options as static readonly; quarantine extracted to method |
| 2.2 | `JsonTodoRepositoryTests.cs` | Unit | N/A (new file) | ✅ (2.1 RED still failing until 2.3) | ✅ Model compiles; repo tests still RED until Persistence exists | ✅ Covered by round-trip test (pending + completed variants) | ➖ None needed (record matches design exactly) |
| 2.3 | `JsonTodoRepositoryTests.cs` | Unit | N/A (new file) | ✅ (from 2.1) | ✅ `dotnet test --filter RepositoryTests` → 6 passed, 0 failed | ✅ See 2.1 row | ✅ Clean — final run 6/6 |

**Test-side fixes during cycle (implementation was correct; tests adjusted, assertions never weakened):**
1. `Assert.Empty(coll, msg)` → no message overload in xUnit 2.9.3 (CS1501) — removed the cosmetic message arg.
2. `Assert.Single(coll, "msg")` → xUnit 2.9.3 binds the string to `Assert.Single<T>(IEnumerable<T>, T expected)`, treating the message as the *expected item* — restructured to `Assert.Single(quarantined)` + `Assert.StartsWith("todos.json.corrupt-", Path.GetFileName(quarantined[0]))`, which is exactly what design.md prescribes (assert prefix + existence, not the dynamic full name).

## Work Unit Evidence (Slice 1)

| Evidence | Required value |
|---|---|
| Focused test command and exact result | `dotnet test --filter RepositoryTests` → GREEN: `Correctas! - Con error: 0, Superado: 6, Omitido: 0, Total: 6` (TodoApp.Tests.dll, 354 ms). RED for the same filter: `error CS0234: 'Models'/'Persistence' no existe en el espacio de nombres 'TodoApp'` (build failed, 0 tests ran). |
| Runtime harness command/scenario and exact result | Explicit `N/A` — no runtime boundary in this slice per tasks.md work-unit table ("N/A — temp-dir unit tests"). Real I/O is exercised: File.Move rename, quarantine rename, Flush(true), temp dirs — all through real filesystem calls in the unit tests (not mocks). |
| Rollback boundary | Per tasks.md work-unit table: delete `src/TodoApp/Models/`, `src/TodoApp/Persistence/`, `tests/TodoApp.Tests/JsonTodoRepositoryTests.cs` and revert the csproj ProjectReference → removes this slice without touching openspec/ or the Slice 0 files. Atomic git: drop `9533e58` → back to scaffold state. |

## Work-Unit Commits (Slice 1)

| Work unit | Commit | Message | Contents |
|-----------|--------|---------|----------|
| 2 — repository & model | `9533e58` | `feat(repo): add TodoItem model and JSON repository with atomic persistence` | `TodoItem.cs`, `ITodoRepository.cs`, `JsonTodoRepository.cs`, `JsonTodoRepositoryTests.cs`, `TodoApp.Tests.csproj` (5 files, +264, 0 deletions) |

264 changed lines (additions only) — well under the 400-line review budget. Tests shipped in the same commit as the behavior they verify (work-unit-commits rule).

## Verification Evidence (Slice 1)

- RED: `dotnet test --filter RepositoryTests` → build failed, `CS0234: El tipo o el nombre del espacio de nombres 'Models' no existe en el espacio de nombres 'TodoApp'` + same for `Persistence` (test file referenced production code that did not exist yet).
- GREEN: `dotnet test --filter RepositoryTests` → `Superado: 6, Con error: 0, Total: 6`.
- Full suite: `dotnet test` → `Superado: 7, Con error: 0, Total: 7` (6 repo + 1 template UnitTest1).
- No `.tmp` residue: `find . -name "*.tmp" -not -path "./.git/*"` → 0 files.
- `git status --porcelain` after commit → only OpenSpec tracking artifacts modified (intentionally uncommitted, per Slice 0 convention).

## Deviations from Design (Slice 1)

1. **Ctor signature**: design.md wrote `(string path, TimeProvider? clock = null, TextWriter? warningLog = null)` while also specifying a "default path". Implemented as `string? path = null` so `DefaultPath_UsesTodosJsonInProjectFolder` is testable and the default `Path.Combine(Environment.CurrentDirectory, "todos.json")` is real behavior, not dead code. No behavior change; purely makes the design's stated default path observable.
2. **`{Guid:N8}` notation**: design.md's `corrupt-{ts}-{Guid:N8}` is not valid C# — `Guid` format specifiers accept no precision (`N8` throws `FormatException`, caught by the corrupt-file test). Implemented design intent (8-hex suffix) as `Guid.NewGuid().ToString("N")[..8]`. Test asserts only the `todos.json.corrupt-` prefix + existence, per design note, so the timestamp/hex suffix stays dynamic.
3. **ProjectReference**: not in any task text; required for the test project to compile against `src/TodoApp`. Added to `TodoApp.Tests.csproj` (scaffold completeness — Slice 0's `dotnet sln add` only linked the solution).

## Issues Found (Slice 1)

- Template `tests/TodoApp.Tests/UnitTest1.cs` (empty test, no assertions) still existed from the scaffold. Out of Slice 1 scope — removed in Slice 3 (task 4.4).

---

# PART E — Prior Slice 0 (Baseline & Scaffold, merged — do not lose)

## Completed Tasks (Slice 0)

- [x] 1.1 `git init`; `.gitignore` (`bin/`, `obj/`, `todos.json`, `.vs/`); baseline commit. Verify: `git status --porcelain` clean.
- [x] 1.2 Scaffold: solution + console + xunit projects added to sln. Verify: `dotnet build` succeeds (0 warnings, 0 errors).

## Files Created (Slice 0)

| File | Action | What Was Done |
|------|--------|---------------|
| `.gitignore` | Created | Ignore rules: `bin/`, `obj/`, `todos.json`, `.vs/` |
| `.git/` | Created | Repo initialized, default branch renamed `master` → `main` (stacked-to-main chain) |
| `TodoApp.sln` | Created | Classic VS solution (`.sln` format forced via `dotnet new sln --format sln`; SDK 10 defaulted to `.slnx`) binding `src/TodoApp` + `tests/TodoApp.Tests` |
| `src/TodoApp/TodoApp.csproj` | Created (template) | Console Exe, `net10.0`, ImplicitUsings + Nullable enabled |
| `src/TodoApp/Program.cs` | Created (template) | Template hello-world — rewritten in Slice 3 |
| `tests/TodoApp.Tests/TodoApp.Tests.csproj` | Created (template) | xUnit project, `net10.0`; xunit 2.9.3, Test.Sdk 17.14.1, runner 3.1.4, coverlet 6.0.4 |
| `tests/TodoApp.Tests/UnitTest1.cs` | Created (template) | Template placeholder test — removed in Slice 3 |

## TDD Cycle Evidence (Slice 0)

| Task | Test File | Layer | Safety Net | RED | GREEN | TRIANGULATE | REFACTOR |
|------|-----------|-------|------------|-----|-------|-------------|----------|
| 1.1 | N/A | N/A | N/A (new repo) | ➖ No behavior | N/A — gate is `git status --porcelain` clean | ➖ No behavior | ➖ None needed |
| 1.2 | N/A | N/A | N/A (new scaffold) | ➖ No behavior | N/A — gate is `dotnet build` (0 warn / 0 err) | ➖ No behavior | ➖ None needed |

**Reason for N/A**: Slice 0 is purely structural (repo init + project scaffold). The spec's behavioral requirements carry no testable behavior until Slices 1–3; RED → GREEN cycles start at task 2.1 (Slice 1).

## Work Unit Evidence (Slice 0)

| Evidence | Required value |
|---|---|
| Focused test command and exact result | `dotnet build TodoApp.sln` → Build succeeded, 0 warnings, 0 errors. No test runner invoked in Slice 0 — no behavior exists. |
| Runtime harness command/scenario and exact result | Explicit `N/A` — no runtime boundary exists yet (`Program.cs` was template hello-world, wired in Slice 3). |
| Rollback boundary | `rm -rf .git .gitignore TodoApp.sln src tests` reverts the slice without touching `openspec/`. Drop `1dd710b` to keep baseline only; drop both → pristine dir. |

## Work-Unit Commits (Slice 0)

| Work unit | Commit | Message | Contents |
|-----------|--------|---------|----------|
| 0 — repo baseline | `084d070` | `chore: initialize repository baseline` | `.gitignore`, `openspec/`, `.atl/` (10 files, +597) |
| 1 — scaffold | `1dd710b` | `build: scaffold TodoApp solution with console and xunit projects` | `TodoApp.sln`, `src/TodoApp/*`, `tests/TodoApp.Tests/*` (5 files, +99) |

Conventional commits only, no AI attribution, no `Co-Authored-By` trailers. Both commits on `main`.

## Verification Evidence (Slice 0)

- `git status --porcelain` → empty (clean) after task 1.1 baseline commit.
- `dotnet build TodoApp.sln` → Build succeeded, 0 warnings, 0 errors.
- `git status --porcelain --ignored` confirms `bin/`/`obj/` ignored for both projects.
- `git log --oneline` → `1dd710b` / `084d070`.

## Deviations from Design (Slice 0)

None for implementation. Tooling note (not a deviation): SDK 10.0.110 defaults `dotnet new sln` to `.slnx`; `--format sln` used to match task/rollback naming. `.slnx` removed.

## Issues Found (Slice 0)

None.

---

# PART F — Architecture Revision: Task Id is int auto-increment (supersedes Slice 4 show-ids)

**Decision (user + maintainer, approved)**: task Id switches from `Guid` to `int` auto-increment (1, 2, 3…). Rationale: single-user, single local JSON file, no delete feature → Guid's merge-safety and no-max-tracking advantages don't apply; int makes the menu UX natural (list shows `1. Buy milk`, complete by typing `1`) and eliminates prefix-completion complexity entirely.

**Status**: Slice 4's show-ids work (commit `efce08e` — `feat(ui): show short task id in pending and completed lists`) is **superseded**: the commit remains in history, but its feature (8-hex ShortId prefix display) is REPLACED by the int-id display. The `ShortId` helper and Guid-based list format are obsolete.

**Next apply batch (pending)**: redo the model/repo/service/menu with `int Id` — `TodoItem(int Id, ...)`, `Complete(int id)`, next-id `max(Id)+1` on load (empty → 1) in the service layer, menu list shows `[ ] 1 Buy milk` / `[x] 1 Buy milk`, Complete reads via `int.TryParse`. Tasks 2.2, 3.1, 3.2, 4.1, 4.2 in `tasks.md` reflect the int contract; obsolete tasks 4.5/4.6 (ShortId prefix feature) removed. Old Guid-id `todos.json` files fail int parsing → handled by the tolerant-load quarantine policy (AD-1): backup `todos.json.corrupt-{ts}-{Guid:N8}` + start empty. No spec requirement change needed ("unique Id" without type).

---

# PART G — Architecture Revision: int id (CURRENT slice — the int redo batch)

**Change**: todoapp
**Slice**: 5 — int-id revision (task Id: `Guid` → `int` auto-increment). **ALL implementation tasks complete — ready for verify.**
**Mode**: Strict TDD (active) — RED→GREEN cycles executed for every redo task
**Date**: 2026-08-05
**Commit SHAs**: prior slices `084d070` `1dd710b` `9533e58` `0071378` `96ffa32` `efce08e`; int revision work unit `5c3ad2b` (on `main`). Superseded Guid ShortId commit `efce08e` remains in history.

## What Changed

Task Id switched from `Guid` to `int` auto-increment across the whole app, per design AD-7 (maintainer-approved architecture revision):

| File | Action | What Was Done |
|------|--------|---------------|
| `src/TodoApp/Models/TodoItem.cs` | Modified | `TodoItem(Guid Id, ...)` → `TodoItem(int Id, ...)`. `[JsonIgnore] IsCompleted` unchanged. |
| `src/TodoApp/Services/ITodoService.cs` | Modified | `Complete(Guid id)` → `Complete(int id)`. `CompleteOutcome` unchanged. |
| `src/TodoApp/Services/TodoService.cs` | Modified | `Add` computes next id in the SERVICE layer: `_items.Count == 0 ? 1 : _items.Max(item => item.Id) + 1` (design AD-7 — repository stays a dumb store). `Complete(int id)`. |
| `src/TodoApp/UI/MenuLoop.cs` | Modified | `ShortId(Guid)` helper REMOVED. Pending/completed lists emit `[ ] {item.Id} {title}` / `[x] {item.Id} {title}`. `CompleteTask` parses via `int.TryParse`, invalid → `Invalid task Id.` + re-prompt. |
| `src/TodoApp/Persistence/JsonTodoRepository.cs` | Unchanged | Dumb store — model type flows through; no next-id logic (verified: builds + all repo tests green). |
| `src/TodoApp/Program.cs` | Unchanged | Wiring passes no ids — nothing to change. |
| `tests/TodoApp.Tests/JsonTodoRepositoryTests.cs` | Modified | Seeds use int ids (`new TodoItem(1, ...)` / `TodoItem(2, ...)`); round-trip test now asserts numeric JSON ids: `"id": 1`, `"id": 2`, and `DoesNotContain("\"id\": \"")` (ids are numbers, never strings). |
| `tests/TodoApp.Tests/TodoServiceTests.cs` | Modified | Seeds use int ids; `Complete_UnknownId_ReturnsNotFound` → `Complete_UnknownIntId_ReturnsNotFound` (`Complete(999)`); +3 NEW auto-increment tests: `Add_FirstTask_GetsId1`, `Add_SecondTask_GetsId2`, `Add_EmptyRepository_FirstTaskGetsId1` (guards the empty-list → 1 branch against `Max()` on empty). |
| `tests/TodoApp.Tests/MenuLoopTests.cs` | Modified | `Run_ListPending_ShowsIdPrefix` / `Run_ListCompleted_ShowsIdPrefix` → `Run_ListPending_ShowsIntId` / `Run_ListCompleted_ShowsIntId` (assert `[ ] 1 Buy milk` / `[x] 1 Buy milk`). `Run_AddListCompleteExit_EndToEnd` completes by typing the NUMBER `1` and asserts exact auto-increment id 2 for the runtime-added "Buy milk" (`[ ] 2 Buy milk` — stronger than the old regex shape). `Run_InvalidTaskId_ShowsErrorAndReprompts` uses `abc` (non-int → `Invalid task Id.`) then `999` (valid int, unknown → `Task not found.`). |
| `.gitignore` | Modified | +`todos.json.corrupt-*` — quarantine backups are runtime artifacts (like `todos.json`); the int migration makes old Guid files produce them. |

## TDD Cycle Evidence (strict TDD) — int redo batch

| Task | Test File | Layer | Safety Net | RED | GREEN | TRIANGULATE | REFACTOR |
|------|-----------|-------|------------|-----|-------|-------------|----------|
| 2.2 | `JsonTodoRepositoryTests.cs` | Unit (repo, temp-dir) | ✅ 25/25 full suite baseline (pre-edit) | ✅ Written first — RED via compile-time CS1503 (`int` → `Guid` on `TodoItem(...)` seeds) | ✅ Model `int Id`; repo tests pass once repo compiles | ✅ Round-trip covers pending + completed; JSON numeric-id assertions (`"id": 1`/`"id": 2`/no `"id": "`) | ➖ None needed (record matches design AD-7 exactly) |
| 2.3 | `JsonTodoRepositoryTests.cs` | Unit | ✅ (above) | ✅ (from 2.2 — CS1503 build failures) | ✅ `dotnet test --filter RepositoryTests` → 6/6 | ✅ 6 behaviors incl. numeric-JSON round-trip | ✅ Clean — no repo code changed at all (dumb store verified) |
| 3.1 | `TodoServiceTests.cs` | Unit (service over fake repo/clock) | ✅ (above) | ✅ Written first — RED: CS1503 (`int` → `Guid` on `Complete(1)`/`Complete(999)`), CS0019 (`Guid` vs `int` on `t.Id == 1`), CS1503 `int` → `DateTime` on `Assert.Equal(1, task.Id)` | ✅ 14/14 service tests pass (11 prior + 3 new auto-increment) | ✅ Auto-increment: first→1, second→2, empty-repo→1 (guards `Max()` on empty); unknown int 999 → NotFound; already-completed no-re-save; pending sets UTC + persists | ✅ `CreateService` helper + nested fakes unchanged; next-id logic extracted inline with explicit empty guard |
| 3.2 | `TodoServiceTests.cs` | Unit | ✅ (above) | ✅ (from 3.1) | ✅ `dotnet test --filter ServiceTests` → 14/14 | ✅ See 3.1 row — every assertion drives real `TodoService` (next-id, filter, order, validate, idempotency) | ✅ Clean — final run 14/14 |
| 4.1 | `MenuLoopTests.cs` | Integration (menu over real service; StringReader/StringWriter) | ✅ (above) | ✅ Written first — RED: CS1503 `int` → `Guid` on `new TodoItem(1, ...)` seeds | ✅ 8/8 menu tests pass | ✅ Complete by typing the NUMBER `1` (end-to-end); int display in both lists; `abc` non-int → `Invalid task Id.`; `999` valid-int-unknown → `Task not found.`; exact auto-increment id 2 assertion | ✅ `ShortId` helper deleted; single `{item.Id}` interpolation in both lists |
| 4.2 | `MenuLoopTests.cs` | Integration | ✅ (above) | ✅ (from 4.1) | ✅ `dotnet test --filter MenuTests` → 8/8 | ✅ See 4.1 row | ✅ Clean — final run 8/8 |
| 4.3 | N/A (build gate) | N/A | ✅ (above) | ➖ No new behavior — wiring unchanged | ✅ `dotnet build TodoApp.sln` → 0 warnings, 0 errors | ➖ Single path (repo→service→loop) | ➖ None needed |
| 4.4 | full suite + smoke | E2E | ✅ (above) | ➖ No new behavior — verification slice | ✅ `dotnet test` → 28/28; smoke below | ➖ Single smoke scenario per task text | ➖ None needed |

**Test-side changes during the cycle (deliberate, documented, assertions NEVER weakened)**:
1. Repo seeds `Guid.NewGuid()` → int ids; round-trip now asserts the numeric JSON form (stronger: pins `"id": 1` as a number).
2. `Add_ValidTitle_ReturnsTaskWithUtcCreatedAt`: `Assert.NotEqual(Guid.Empty, task.Id)` → `Assert.Equal(1, task.Id)` — stronger (pins auto-increment).
3. `Complete_UnknownId_ReturnsNotFound` → renamed `Complete_UnknownIntId_ReturnsNotFound` per REVISED task 3.1; completes `999`.
4. Menu prefix tests rewritten from 8-hex Guid prefix → exact int id (names updated to `_ShowsIntId`); end-to-end now completes by typing `1` and asserts the runtime-added task gets exactly id 2 (replaces the `[0-9a-f]{8}` shape regex with a stronger exact assertion).

## Work Unit Evidence (all modes)

| Evidence | Required value |
|---|---|
| Focused test command and exact result | RED: `dotnet test --filter "RepositoryTests\|ServiceTests\|MenuTests"` → build failed, 0 tests ran; 36+ compile errors — `CS1503` (`int`→`System.Guid` on `TodoItem(...)`/`Complete(...)`; `Guid`→`DateTime` on `Assert.Equal(1, task.Id)`) and `CS0019` (`Guid` vs `int` on `t.Id == 1`). GREEN same filter: `Correctas! - Con error: 0, Superado: 28, Omitido: 0, Total: 28` (6 repo + 14 service + 8 menu). |
| Runtime harness command/scenario and exact result | `printf "1\nBuy milk\n2\n4\n1\n3\n0\n" \| dotnet run --project src/TodoApp` → `Added: Buy milk` → `[ ] 1 Buy milk` → `Task Id:` + `1` → `Task completed.` → `[x] 1 Buy milk` → exit 0. `todos.json` = `"id": 1` (number, not string) with UTC `+00:00` timestamps. The PRE-EXISTING Guid-id `todos.json` was auto-quarantined to `todos.json.corrupt-20260805212425378-656bf074` and the app started empty then assigned id 1 — real-world proof of the AD-1/AD-7 tolerant-load path. `find . -name "*.tmp" -not -path "./.git/*"` → 0 files. |
| Rollback boundary | `git revert 5c3ad2b` restores the Guid contract (or reset to `efce08e`). Superseded commit `efce08e` (ShortId display) REMAINS in history per the approved decision — it is not reverted, only superseded. Files in this unit: `TodoItem.cs`, `ITodoService.cs`, `TodoService.cs`, `MenuLoop.cs`, 3 test files, `.gitignore` (+1 quarantine line). Reverting drops the int contract without touching Slices 0–3 behavior or `openspec/`. |

## Work-Unit Commit (main branch, conventional, no AI attribution)

| Work unit | Commit | Message | Contents |
|-----------|--------|---------|----------|
| 6 — int id revision | `5c3ad2b` | `refactor(model): switch task ids from Guid to int auto-increment` | `TodoItem.cs`, `ITodoService.cs`, `TodoService.cs`, `MenuLoop.cs`, `JsonTodoRepositoryTests.cs`, `TodoServiceTests.cs`, `MenuLoopTests.cs`, `.gitignore` (8 files, +89/−54 = 143 changed lines) |

143 changed lines — well under the 400-line review budget. Tests shipped in the same commit as the behavior they verify (work-unit-commits rule). Commit is a single focused work unit on `main`, PR-ready once a remote exists.

## Verification Evidence

- RED: focused filters → build failed, 0 tests ran; 36+ CS1503/CS0019 signature-mismatch errors (`int`↔`Guid` on `TodoItem`/`Complete`/assertions) — the int contract is enforced by the compiler before a single assertion runs.
- GREEN focused: `dotnet test --filter "RepositoryTests|ServiceTests|MenuTests"` → `Superado: 28, Con error: 0, Total: 28` (6 repo + 14 service + 8 menu).
- Full suite: `dotnet test` → `Superado: 28, Con error: 0, Total: 28`.
- Build: `dotnet build TodoApp.sln` → 0 warnings, 0 errors.
- Smoke: `printf "1\nBuy milk\n2\n4\n1\n3\n0\n" | dotnet run --project src/TodoApp` → `[ ] 1 Buy milk`, complete by typing `1`, `[x] 1 Buy milk`, exit 0; `todos.json` has numeric `"id": 1`; old Guid file quarantined (`todos.json.corrupt-*`), 0 `.tmp` residue.
- `git status --porcelain` after commit → only OpenSpec tracking artifacts modified (intentionally uncommitted, per Slice 0 convention).

## Deviations from Design

None — implementation matches design AD-7 exactly: `TodoItem(int Id, ...)`, service-layer `max(Id)+1` next-id (empty → 1), `Complete(int id)`, menu `[ ] 1 Buy milk` / `[x] 1 Buy milk` + `int.TryParse` complete, repository unchanged (dumb store), `JsonSerializerOptions` unchanged (CamelCase, WriteIndented). Quarantine/tmp naming still uses `Guid` (AD-1/AD-2) — unrelated to task ids, left as-is. Old Guid-id `todos.json` handled by tolerant-load quarantine (proven in smoke). Obsolete tasks 4.5/4.6 removed from `tasks.md`.

## Issues Found

- None new. Carried risk (design AD-7, documented): `max(Id)+1` can collide on hand-edited `todos.json` or a future delete feature — accepted for this single-user, no-delete app. The prefix-completion product finding from Slice 4 is RESOLVED by design — int ids are short, displayed exactly, and complete accepts exactly what the list shows.

## Status: ALL IMPLEMENTATION TASKS COMPLETE — READY FOR VERIFY

All redo tasks (2.2, 2.3, 3.1, 3.2, 4.1, 4.2, 4.3, 4.4) verified `[x]` against the int contract in `tasks.md` (note added to the Architecture Revision header). Full suite 28/28, build clean, smoke passed with numeric int ids end-to-end, int revision committed locally. `state.yaml` → `slice_5_int_id_revision: done`.

## PR Readiness (delivery note)

No git remote is configured in this environment — confirmed `git remote -v` empty. NO `gh pr create` or remote operations attempted; local commit only. The int-revision work unit is PR-ready (`stacked-to-main`) once a remote exists, and can replace/supersede the ShortId slice (`efce08e`) in the eventual PR chain. OpenSpec tracking artifacts (`apply-progress.md`, `tasks.md` checkboxes, `state.yaml`) intentionally left uncommitted for the orchestrator delivery decision.

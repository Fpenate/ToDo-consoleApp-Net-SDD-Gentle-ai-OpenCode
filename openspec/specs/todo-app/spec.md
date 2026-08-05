# todo-app Specification

## Purpose

Menu-driven console task manager (`TodoApp`): add, list pending/completed, complete tasks; JSON persistence to `todos.json`; zero third-party deps; verified via `dotnet test` (xUnit, strict TDD).

## Requirements

### Requirement: Add a Task

The system MUST create a task from a non-blank title and MUST reject blank/whitespace-only titles without creating anything.

#### Scenario: Valid title creates a task

- GIVEN a non-blank title
- WHEN added
- THEN a task with unique Id, title, CreatedAt (UTC) is persisted

#### Scenario: Blank title rejected

- GIVEN empty or whitespace-only title
- WHEN added
- THEN no task is created AND an error is reported

### Requirement: List Tasks (Pending / Completed)

The system MUST return only pending tasks (no CompletedAt) or only completed tasks (CompletedAt set) on request, each ordered by CreatedAt ascending.

#### Scenario: Only pending returned

- GIVEN completed and pending tasks exist
- WHEN pending list is requested
- THEN only pending tasks return, ordered by CreatedAt

#### Scenario: No pending tasks

- GIVEN all tasks are completed
- WHEN pending list is requested
- THEN an empty list is returned

#### Scenario: Only completed returned

- GIVEN completed and pending tasks exist
- WHEN completed list is requested
- THEN only completed tasks return, ordered by CreatedAt

#### Scenario: No completed tasks

- GIVEN no task is completed
- WHEN completed list is requested
- THEN an empty list is returned

### Requirement: Complete a Task

The system MUST set CompletedAt (UTC) on completion; MUST be idempotent; MUST report and ignore unknown Ids without creating or modifying anything.

#### Scenario: Complete a pending task

- GIVEN a pending task exists
- WHEN completed by Id
- THEN CompletedAt (UTC) is set AND it appears in the completed list

#### Scenario: Idempotent completion

- GIVEN a task already has CompletedAt
- WHEN completed again by Id
- THEN no error occurs AND CompletedAt is unchanged

#### Scenario: Unknown Id

- GIVEN an Id matching no task
- WHEN completed
- THEN the Id is reported not found AND nothing is created or modified

### Requirement: JSON Persistence

The system MUST persist all tasks to one JSON file, default `todos.json` in the project folder, with injectable path; MUST write atomically (temp file + `File.Move` overwrite) on every mutation.

#### Scenario: Default location

- GIVEN no custom path
- WHEN repository is created
- THEN it uses `todos.json` in the project folder

#### Scenario: Injectable path

- GIVEN a custom path
- WHEN repository is created
- THEN all reads and writes use that path

#### Scenario: Atomic write

- GIVEN tasks are saved
- WHEN repository writes
- THEN JSON is written to a temp file AND moved over `todos.json`, no residue

#### Scenario: Write-through on mutation

- GIVEN a task is added or completed
- WHEN the mutation completes
- THEN `todos.json` reflects it

### Requirement: Tolerant Load

The system MUST treat missing and empty files as an empty list; corrupt JSON MUST be quarantined: renamed `todos.json.corrupt-{timestamp}`, warning logged, start empty.

#### Scenario: Missing file

- GIVEN `todos.json` does not exist
- WHEN repository loads
- THEN an empty list is returned

#### Scenario: Empty file

- GIVEN `todos.json` exists but is empty
- WHEN repository loads
- THEN an empty list is returned

#### Scenario: Corrupt JSON quarantined

- GIVEN `todos.json` has invalid JSON
- WHEN repository loads
- THEN it is renamed `todos.json.corrupt-{timestamp}`, a warning is logged, AND an empty list is returned

### Requirement: Menu-Driven UI

The system MUST offer menu options for add, list pending, list completed, complete, and exit; invalid input MUST re-prompt without crashing.

#### Scenario: All options available

- GIVEN the application starts
- WHEN the menu is displayed
- THEN add, list pending, list completed, complete, and exit are available

#### Scenario: Invalid input re-prompts

- GIVEN the user enters an unknown option
- WHEN processed
- THEN an error is shown AND the menu is re-displayed

#### Scenario: Exit terminates

- GIVEN the user selects exit
- WHEN the loop processes it
- THEN the application terminates

### Requirement: UTC Timestamps at Service Boundary

The system MUST record CreatedAt and CompletedAt in UTC at the service boundary; local time MUST NOT be persisted.

#### Scenario: Timestamps are UTC

- GIVEN a task is added or completed
- WHEN timestamps are recorded
- THEN CreatedAt and CompletedAt are UTC

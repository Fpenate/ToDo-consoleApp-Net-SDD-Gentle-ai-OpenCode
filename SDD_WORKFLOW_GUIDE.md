# Guía del flujo SDD en opencode + gentle-ai — Proyecto ToDoApp

Documento de aprendizaje que resume qué se hizo en cada fase del ciclo SDD (Spec-Driven Development) para construir ToDoApp, cómo fluye el trabajo entre el orquestador, los sub-agentes y la CLI nativa `gentle-ai`, y qué contratos gobiernan cada decisión.

> Alcance: este documento describe el ciclo real completado el 2026-08-05. Los nombres de artefactos, commits y cifras corresponden a ese proyecto y sirven como ejemplo verificable.

---

## Resumen del ciclo en una línea

Se construyó una aplicación de consola en C#/.NET 10 (agregar, listar pendientes, listar completadas, completar tareas, persistencia JSON) recorriendo el pipeline SDD completo: **preflight → init → explore → propose → spec → design → tasks → apply → verify → archive**, con 28 pruebas verdes, 20/20 escenarios de spec cumplidos y el cambio archivado en el baseline.

---

## Diagrama de flujo

### Versión Mermaid (se renderiza en GitHub/VS Code con extensión)

```mermaid
flowchart TD
    U[Usuario: "quiero una ToDoApp con SDD"]
    P[SDD Session Preflight<br/>ritmo / artefactos / PRs / revisión]
    I[sdd-init<br/>detecta stack, activa TDD estricto]
    E[sdd-explore<br/>investiga opciones y tradeoffs]
    PR[sdd-propose<br/>intención, alcance, decisiones de producto]
    S[sdd-spec<br/>requisitos RFC 2119 + escenarios GWT]
    D[sdd-design<br/>decisiones de arquitectura AD]
    T[sdd-tasks<br/>tareas por slice + forecast de revisión]
    RW[Review Workload Guard<br/>auto-chain → elegir estrategia de cadena]
    A[sdd-apply<br/>slices con RED→GREEN, commits por work unit]
    G{Gatekeeper<br/>valida contrato, artefactos y sin drift}
    V[sdd-verify<br/>suite + matriz de cumplimiento]
    ARC[sdd-archive<br/>spec al baseline, cambio cerrado]
    N[Native dispatcher<br/>gentle-ai sdd-status]
    L[Native runtime ledger<br/>gentle-ai sdd-attempt]

    U --> P --> I --> E --> PR --> S --> D --> T --> RW --> A
    A --> G
    G -- PASS --> V --> ARC
    G -- FAIL --> A
    N -.autoridad de estado.-> G
    L -.presupuesto de intentos.-> A
    N -.nextRecommended.-> E
```

### Versión ASCII (funciona en cualquier editor)

```
Usuario ──> Preflight ──> Init ──> Explore ──> Propose ──> Spec ──> Design ──> Tasks
                                                                              │
                                    ┌─────────────────────────────────────────┘
                                    ▼
                          Review Workload Guard (auto-chain)
                                    │
                                    ▼
                              Apply (slices 0..n)
                                    │
                                    ▼
                           ┌─── Gatekeeper ───┐
                           │ PASS             │ FAIL
                           ▼                   └─────> re-run 1 vez (con feedback)
                          Verify
                                    │
                                    ▼
                                 Archive ──> cambio cerrado (nextRecommended: sdd-new)
```

---

## Fases en detalle: qué se hizo en cada una

| Fase | Sub-agente | Entrada | Salida | Qué se hizo en ToDoApp |
|------|-----------|---------|--------|------------------------|
| **Preflight** | orquestador (no delegado) | — | 4 decisiones de sesión | ritmo `auto`, artefactos `both` (OpenSpec + Engram), PRs `auto-chain`, presupuesto de revisión 400 líneas |
| **Init** | `sdd-init` | — | contexto de proyecto + capacidades | detectó .NET 10.0.110, activó strict TDD (`dotnet test`, xUnit), creó `openspec/config.yaml`, guardó contexto en Engram (#25) |
| **Explore** | `sdd-explore` | request del usuario | exploración | comparó layouts (solución + tests vs Core), persistencia (JSON single-file atómico), modelo (Guid vs int), menú (plain loop vs Spectre); recomendó 2 proyectos, cero deps (#28, `exploration.md`) |
| **Propose** | `sdd-propose` | exploración | propuesta | definió intención, alcance in/out, decisión de producto (archivo corrupto → cuarentena + arrancar limpio), criterios de éxito (#29, `proposal.md`, `state.yaml`) |
| **Spec** | `sdd-spec` | propuesta | delta spec | 7 requisitos MUST y 20 escenarios Given/When/Then cubriendo agregar/listar/completar/persistencia/menú/UTC (#30, `specs/todo-app/spec.md`) |
| **Design** | `sdd-design` | spec + propuesta | diseño técnico | 7 decisiones de arquitectura (AD-1..7): cuarentena con colisión-safe, write atómico, `TimeProvider`, 5 opciones de menú, `DateTimeOffset`, record inmutable, y luego AD-7 int auto-increment (#31, `design.md`) |
| **Tasks** | `sdd-tasks` | spec + design | plan de tareas | 11 tareas en slices (baseline → repo → service → UI), cada una con RED test, comando de verificación, work unit y rollback; forecast ~350-500 líneas → chained PRs (#33, `tasks.md`) |
| **Apply** | `sdd-apply` | tasks + spec + design | implementación | 6 commits de work unit en `main`: `084d070` baseline, `1dd710b` scaffold, `9533e58` repo, `0071378` service, `96ffa32` UI, `5c3ad2b` revisión int-id (supersede `efce08e` ShortId) (#34, `apply-progress.md`) |
| **Verify** | `sdd-verify` | spec + tasks + progress | reporte de verificación | 28/28 tests, build 0 warnings, 20/20 escenarios COMPLIANT, veredicto `pass` validado por `gentle-ai sdd-verify-validate` (#38, `verify-report.md`) |
| **Archive** | `sdd-archive` | todos los artefactos | cierre | spec `todo-app` materializada en `openspec/specs/todo-app/spec.md`, cambio movido a `openspec/changes/archive/2026-08-05-todoapp/`, estado `archived` (#40, `archive-report.md`) |

---

## Cómo se usan opencode y gentle-ai juntos en SDD

### Los actores

| Actor | Rol | Ejemplo en este ciclo |
|-------|-----|------------------------|
| **Orquestador** (`gentle-orchestrator`) | Coordina, NO ejecuta. Mantiene una conversación delgada, delega todo trabajo real, valida entre fases y sintetiza resultados. | Preflight, gatekeeper, guard de carga de revisión, decisiones de entrega |
| **Sub-agentes de fase** (`sdd-init`, `sdd-explore`, `sdd-propose`, `sdd-spec`, `sdd-design`, `sdd-tasks`, `sdd-apply`, `sdd-verify`, `sdd-archive`) | Ejecutan una fase con contexto fresco. Reciben solo el alcance, las skills pre-resueltas y las referencias a artefactos (no el contenido completo). | Cada fase del pipeline |
| **Sub-agentes de soporte** (`explore`, `general`, `work-unit-commits`, `chained-pr`, `branch-pr`) | Lectura de mapeo, escritores, planificación de commits/PRs. | Validador fresco del design, revisión de artefactos para int-id |
| **CLI nativa** `gentle-ai` | Autoridad de estado (dispatcher) y presupuesto de intentos (runtime ledger). | `sdd-status`, `sdd-attempt begin/finish/reset`, `sdd-verify-validate` |
| **Engram** | Memoria persistente entre sesiones y dentro de la sesión. | Observaciones #25..#40, topic keys `sdd/todoapp/*` |
| **OpenSpec** | Artefactos en archivos compartibles. | `openspec/config.yaml`, `openspec/changes/...`, `openspec/specs/...` |

### Contratos que gobiernan el flujo

1. **Preflight de sesión (gate duro)** — antes de cualquier fase SDD se fijan 4 decisiones en un único bloque: ritmo (`interactive`/`auto`), artefactos (`openspec`/`engram`/`both`), estrategia de PRs (`ask-on-risk`/`auto-chain`/`single-pr`) y presupuesto de revisión (líneas máximas antes de frenar). Se cachean para toda la sesión.
2. **Result Contract** — cada sub-agente devuelve `status`, `executive_summary`, `artifacts`, `next_recommended`, `risks`, `skill_resolution`. El orquestador no acepta una fase sin ese contrato.
3. **Grafo de dependencias** — `proposal → specs → design → tasks → apply → verify → archive`. `next_recommended` debe seguir el grafo; si no, el gatekeeper lo detecta.
4. **Gatekeeper (modo auto)** — después de cada fase, el orquestador valida: contrato completo, artefactos reales y legibles (los lee de vuelta), sin paths inventados, sin drift de alcance, routing coherente. En fases de riesgo medio (design, apply) usa un validador en contexto fresco. En fallo: re-run exactamente una vez con feedback correctivo; segundo fallo → detener la cadena y reportar.
5. **Review Workload Guard** — después de `sdd-tasks`, si el forecast supera el presupuesto de líneas o recomienda chained PRs, el orquestador aplica la estrategia cacheada. Con `auto-chain` no pregunta por el split, pero si `chain_strategy` no está cacheada, la pregunta (stacked-to-main vs feature-branch-chain).
6. **Native dispatcher** (`gentle-ai sdd-status --json --instructions`) — para store `openspec`/`hybrid` es la autoridad de estado: `nextRecommended`, dependencias, blockers, instrucciones de fase. El orquestador rutea solo por ese valor, nunca por texto libre.
7. **Runtime ledger** (`gentle-ai sdd-attempt`) — el presupuesto de intentos de runtime vive en el common-dir de git: `status` → `begin` → `finish` (passed/failed/interrupted). Un intento activo no se relanza; un reset es decisión explícita del maintainer. `evidence_revision` exige sha256 de 64 hex.
8. **Lossless blocking prompts** — cualquier decisión que bloquee progreso se presenta completa (sin resumir opciones). Con runtime nativo disponible se usa `question`; si no, se emite el sobre completo y se detiene.
9. **Skills resueltas por el orquestador** — el registry (`.atl/skill-registry.md` / Engram) se lee una vez; cada sub-agente recibe las rutas exactas de `SKILL.md` que debe leer antes de trabajar (`skill_resolution: paths-injected`).

### El ciclo de trabajo real paso a paso

1. **El usuario pide una feature con SDD** → el orquestador NO implementa: arranca con el preflight (4 preguntas en un bloque).
2. **Init guard** → busca `sdd-init/{proyecto}` en Engram; si no existe, delega `sdd-init` (detecta stack, activa TDD estricto, crea config).
3. **Planning** → explore → propose → spec → design → tasks. Cada fase se delega a un sub-agente fresco con las skills pre-resueltas y las referencias de los artefactos previos. El sub-agente lee los artefactos directamente del backend y persiste los suyos en ambos (Engram + OpenSpec).
4. **Gatekeeper entre fases** → el orquestador lee de vuelta los artefactos, verifica el contrato y el grafo, y recién entonces lanza la fase siguiente. En `auto`, el usuario solo ve el resumen; se interrumpe solo ante un problema real.
5. **Apply por slices** → con `auto-chain`, la implementación se parte en work units autónomos (cada uno con commit propio y su test). El orquestador consume el ordinal del runtime ledger antes de lanzar.
6. **Verify** → el sub-agente corre la suite, arma la matriz spec→tests y el reporte se valida con `gentle-ai sdd-verify-validate`.
7. **Archive** → el delta spec se materializa en el baseline, el cambio se mueve a `openspec/changes/archive/` y el dispatcher confirma el cierre (`nextRecommended: sdd-new`).

---

## El momento que enseñó más: Guid → int

Durante el ciclo, el gatekeeper corrió un smoke test del orquestador que reveló un fallo de producto real: las listas mostraban un prefijo de 8 caracteres del GUID, pero el flujo de completar solo aceptaba el GUID completo de 32 — el valor visible era inusable. La spec y el design cumplían su contrato, pero la app no.

Lección registrada: **el smoke test del orquestador detecta brechas de producto que la conformidad con documentos no ve.** El usuario propuso cambiar el Id a `int` auto-incremental y fue la decisión correcta para una app de un solo usuario y un solo archivo (design AD-7). El re-run correctivo con un sub-agente reanudado devolvió vacío, y el gatekeeper hizo lo que debe: detener la cadena, reportar y dejar la decisión al maintainer (reset explícito del ledger).

---

## Checklist de verificación del ciclo

- [ ] Preflight de sesión con las 4 decisiones explícitas
- [ ] Init guard resuelto (Engram `sdd-init/{proyecto}`)
- [ ] Cada fase devolvió el Result Contract y `next_recommended` siguió el grafo
- [ ] Cada artefacto se leyó de vuelta (Engram + OpenSpec) antes de avanzar
- [ ] Forecast de revisión evaluado (auto-chain aplicado, estrategia cacheada)
- [ ] Runtime ledger: cada intento `begin` → `finish` (passed/failed/interrupted)
- [ ] Verify con veredicto `pass` validado por la CLI nativa
- [ ] Archive: spec en baseline, cambio cerrado, dispatcher en `sdd-new`

---

## Próximo paso

El ciclo SDD terminó; la app corre con `dotnet run --project src/TodoApp`. La entrega (PRs 0-3) está lista para push pero **no hay remote git configurado**: el siguiente paso es crear el repo remoto y aplicar la cadena `stacked-to-main` elegida en el preflight.

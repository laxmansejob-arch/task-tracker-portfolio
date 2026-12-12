# TaskTracker UI (Angular 22)

An accessible, responsive single-page app for the TaskTracker API. It's built with standalone components, signals, reactive forms, lazy-loaded routes and typed `HttpClient` services, and targets **WCAG 2.2 AA**.

| Projects | Tasks (filters, inline status, paging) |
|---|---|
| ![Projects](../docs/screenshots/projects.png) | ![Tasks](../docs/screenshots/tasks.png) |
| **Project detail** | **Form validation (error summary + inline errors)** |
| ![Project detail](../docs/screenshots/project-detail.png) | ![Validation](../docs/screenshots/form-validation.png) |
| **Delete confirmation (native `<dialog>`)** | **Mobile, 375px** |
| ![Dialog](../docs/screenshots/delete-dialog.png) | ![Mobile](../docs/screenshots/mobile-projects.png) |

## Architecture

```mermaid
flowchart TB
    subgraph Shell["App shell (app.ts)"]
        skip[Skip link] --- nav["Main nav · aria-current"] --- live["Live region / toast"]
    end
    Shell --> Router["Router<br/>lazy routes · titles · input binding"]
    Router --> PL[ProjectList] & PD[ProjectDetail] & PF[ProjectForm] & TL[TaskList] & TF[TaskForm]
    subgraph Shared["shared/"]
        FE[FieldError] --- ES[ErrorSummary] --- CD[ConfirmDialog] --- SB[Status / Priority badges]
    end
    PL & PD & PF & TL & TF --> Shared
    subgraph Core["core/"]
        PS[ProjectService] --- TS[TaskService] --- AN[AnnouncerService] --- PDH[problem-details helpers]
    end
    PL & PD & PF & TL & TF --> Core
    PS & TS -- "HttpClient · /api (dev proxy)" --> API[(TaskTracker API)]
```

```
src/app/
├── core/       models (typed DTOs), services (HttpClient wrappers, announcer), page-title strategy, ProblemDetails helpers
├── shared/     field-error, error-summary, confirm-dialog, badges, form-errors (message text shared by all forms)
├── features/
│   ├── projects/   project-list, project-detail, project-form
│   ├── tasks/      task-list, task-form
│   └── not-found/
├── app.ts / app.html / app.routes.ts / app.config.ts
└── styles.scss + styles/_tokens.scss   design tokens, layout, components
```

### How the Angular features are used

| Feature | Where |
|---|---|
| **Standalone components**, `OnPush` everywhere, zoneless change detection | every component (no NgModules) |
| **Signals**: `signal`, `computed`, `input()`, `viewChild()`, `toSignal` / `toObservable` | page state (`loading`, `error`, `projects`); route params bound to `input()` via `withComponentInputBinding()` |
| **Signals + RxJS together** | [task-list.ts](task-tracker-ui/src/app/features/tasks/task-list/task-list.ts): a `query` signal → `toObservable` → `switchMap(search)`, so changing a filter cancels the in-flight request; search is debounced |
| **Reactive forms** | typed `nonNullable` form groups, custom cross-field validator `dueAfterStart`, server errors mapped back onto controls |
| **Routing** | lazy `loadComponent` per page, a `title` per route plus a custom `TitleStrategy` ("Tasks \| TaskTracker"), wildcard 404 |
| **Services over HttpClient** | [project.service.ts](task-tracker-ui/src/app/core/services/project.service.ts), [task.service.ts](task-tracker-ui/src/app/core/services/task.service.ts): typed, one method per endpoint, `HttpParams` built only from non-empty filters |

## Accessibility (WCAG 2.2 AA)

| Requirement | Implementation | WCAG |
|---|---|---|
| **Skip link** | The first Tab stop is "Skip to main content". It's visible on focus and moves focus to `<main id="main-content">` | 2.4.1 |
| **Semantic HTML and landmarks** | `header`, `nav aria-label="Main"`, `main`, `footer`, breadcrumb `nav`, one `h1` per page, `section` + `h2`, data tables with `th scope`, `caption` and row headers, `dl` for metadata, `fieldset`/`legend` for the priority radio group | 1.3.1 |
| **Page titles and focus on navigation** | Every route has a unique `<title>`. After a route change, focus moves to the new page's `<h1>` so screen readers announce the page | 2.4.2, 2.4.3 |
| **Keyboard** | Only native controls (links, buttons, selects, radios); no `div` click handlers. Scrollable tables are focusable regions. The dialog is a native `<dialog>` with `showModal()`, which traps focus, closes on Escape and returns focus to the trigger | 2.1.1, 2.1.2 |
| **Visible focus** | A 3px `:focus-visible` outline (6.7:1 against white) with offset on every control. Nothing sticky can cover it | 2.4.7, 2.4.11 |
| **Contrast** | Every text/background pair is at least 4.5:1 and UI borders and focus rings at least 3:1 (table below) | 1.4.3, 1.4.11 |
| **Labeled form errors** | Every input has a `<label for>`. Errors are text linked with `aria-describedby` and flagged with `aria-invalid`. A failed submit shows an **error summary** that takes focus, with links that jump to each field. Server-side errors (such as a duplicate name, 409) appear the same way | 3.3.1, 3.3.2, 3.3.3 |
| **Not color alone** | Status is a text badge. Overdue tasks get an "Overdue" tag. Priority shows text plus a dot. The active nav item is also bold and underlined | 1.4.1 |
| **ARIA only where needed** | `aria-current="page"`, `aria-invalid`, `aria-describedby`, `aria-labelledby` on regions, and one `role="status"` live region for toasts and result counts ("Showing 1–10 of 25 tasks"). No ARIA widgets where native HTML works | 4.1.2, 4.1.3 |
| **Target size** | Buttons and inputs are at least 44px tall (36px for compact table controls), well above the 24px minimum | 2.5.8 |
| **Reflow and zoom** | Fluid grid and `rem` units; no horizontal page scroll at 320px wide. Wide tables scroll inside their own labelled region | 1.4.4, 1.4.10 |
| **Motion** | `prefers-reduced-motion` turns off animations | 2.3.3 (AAA, courtesy) |

### Measured contrast ratios

| Pair | Ratio | Needed |
|---|---|---|
| Body text `#111827` on white | 17.74:1 | 4.5 |
| Muted text `#4B5563` on page background `#F5F7FB` | 7.05:1 | 4.5 |
| Primary `#1D4ED8` on white (links, focus ring) | 6.70:1 | 4.5 |
| White on primary button | 6.70:1 | 4.5 |
| Error `#B91C1C` on error background `#FEF2F2` | 5.91:1 | 4.5 |
| "Done" badge `#166534` on `#DCFCE7` | 6.49:1 | 4.5 |
| "Overdue" tag `#92400E` on `#FEF3C7` | 6.37:1 | 4.5 |
| Input border `#6B7280` on white | 4.83:1 | 3.0 |

### How it was verified

- **axe-core** (WCAG 2.0/2.1/2.2 A + AA rules) run with Playwright against the live app: **0 violations** on the projects list, project detail, the open delete dialog, tasks, the project form in its error state, and the task form.
- **Scripted keyboard checks**: the first Tab reaches the skip link and Enter moves focus to `main`; navigation focuses the new `h1`; the dialog opens with focus on Cancel and Escape returns focus to "Delete project"; the error summary takes focus and its links focus the field.
- **Reflow**: no horizontal scroll at 375px or 320px.
- **Unit tests** assert the accessibility contract: every input has a label, invalid fields get `aria-invalid` and `aria-describedby`, overdue shows text, each row's status select has a unique label, the skip link comes first.
- **Still worth doing by hand**: a pass with NVDA or VoiceOver, and 200% / 400% browser zoom. Automated tools catch roughly a third to a half of issues.

## Tech stack

Angular 22.3 · TypeScript 6 (strict mode, strict templates) · RxJS 7 · SCSS · Vitest 5 + jsdom (via `ng test`) · no UI component library, so all markup and ARIA are hand-written and easy to explain.

## Run it

Prerequisites: Node.js 24.15+ LTS (or 22.22+), and the API running on `http://localhost:5080` (see [backend/README.md](../backend/README.md)).

```bash
cd frontend/task-tracker-ui
npm install
npm start                      # http://localhost:4200, /api is proxied to the API (proxy.conf.json)
npx ng test --watch=false      # 22 unit tests
npm run build                  # production build in dist/ (~84 kB initial transfer)
```

The dev server proxy means the browser only talks to one origin in development. For a deployed build, serve the app and the API under the same host, or add the UI's origin to the API's `Cors:AllowedOrigins`.

## Tests

| Spec | What it checks |
|---|---|
| `project.service.spec`, `task.service.spec` | URLs, HTTP verbs and bodies with `HttpTestingController`; empty filters are left out of the query string |
| `problem-details.spec` | API errors (`Name`) map to form controls (`name`); readable messages for network, 404 and unknown errors |
| `form-errors.spec` | Message text per validator; error summary items in field order |
| `project-form.spec` | Every input labelled; empty submit shows summary + `aria-invalid` + described-by error and doesn't call the API; valid submit trims values and navigates; date-order validator |
| `task-list.spec` | Rows with row headers; result count in a live region; "Overdue" text; unique labels on inline selects; pagination; status PATCH |
| `app.spec` | Skip link is the first focusable element and targets `main`; labelled nav; polite live region |

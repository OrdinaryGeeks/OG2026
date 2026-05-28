# Frontend section: `groupnotetake`

React/Vite section for **GroupNoteTake** — the class-collaboration
product. Shared notes, Q&A threads, quiz heads-ups, and
assignment-change pings, scoped to a study group.

> **Stack reminder** (per repo CLAUDE.md): frontend is **React/Vite +
> TypeScript**, mobile is Flutter, backend is ASP.NET Core + SQL
> Server. Do not propose alternatives.

## Where this lives

| Tier | Folder |
|---|---|
| Frontend (this) | [OrdinaryGeeksFrontend/src/sections/groupnotetake/](.) |
| Backend | [OrdinaryGeeksBackend/src/OrdinaryGeeks.GroupNoteTake/](../../../../OrdinaryGeeksBackend/src/OrdinaryGeeks.GroupNoteTake) |
| Mobile | [OrdinaryGeeksMobile/apps/groupnotetake/](../../../../OrdinaryGeeksMobile/apps/groupnotetake) |

This is a section module as defined in
[ARCHITECTURE.md](../../../../ARCHITECTURE.md). Read that first — the
conventions below come from there.

## Conventions this section follows

- `GroupNoteTakeShell` is the default export of
  [GroupNoteTakeShell.tsx](GroupNoteTakeShell.tsx), lazy-loaded in
  [src/App.tsx](../../App.tsx) under `<ProtectedRoute>`.
- Path prefix `/groupnotetake/*`.
- `<ThemeProvider>` + `<CssBaseline>` are mounted **inside** the
  shell, not at the app root (so plain-CSS sections like Arcade don't
  inherit MUI resets).
- All `<Link>` / `<NavLink to=…>` are absolute paths
  (`/groupnotetake/notes`, not `notes`) — React Router 7's relative-
  resolution compounds otherwise.
- API calls go through [@/api/client](../../api/client.ts) (the shared
  Axios instance that attaches the bearer token) via the wrappers in
  [api/client.ts](api/client.ts).
- Path alias `@groupnotetake/*` is registered in
  [tsconfig.app.json](../../../tsconfig.app.json) and
  [vite.config.ts](../../../vite.config.ts).
- All mutating verbs are `POST` with sub-segments (`/edit`, `/delete`,
  `/leave`, `/unregister`). Bare `PUT`/`DELETE` is eaten by IIS WebDAV
  on WinHost (ARCHITECTURE §6).

## Layout

```
sections/groupnotetake/
  GroupNoteTakeShell.tsx       # routed shell + section MUI theme
  theme.ts                     # local MUI theme (indigo + amber)
  api/
    client.ts                  # all backend wrappers (groups/notes/...)
  components/
    GroupPicker.tsx            # active-group selector reused by feature pages
  pages/
    HomePage.tsx               # tile grid
    GroupsPage.tsx             # create / join / leave / delete groups
    NotesPage.tsx              # shared notes
    QuestionsPage.tsx          # Q&A threads with replies
    QuizAlertsPage.tsx         # surprise-quiz heads-ups
    AssignmentsPage.tsx        # due-date / scope / other updates
  store/
    groupStore.ts              # zustand: groups list + active group id (localStorage-backed)
  types/
    index.ts                   # DTO mirrors of the C# controller records
```

## Run

```powershell
cd OrdinaryGeeksFrontend
npm install
npm run dev
# → http://localhost:5173
# Backend (dev) is proxied: /api/* → http://localhost:5080
```

## What it does

| Tab | Backend route | UI |
|---|---|---|
| Home | — | Tile grid + group picker. |
| Notes | `GET/POST /api/groupnotetake/groups/{id}/notes` | List, create, edit, delete. |
| Questions | `…/questions` + `…/questions/{qid}/replies` | List, ask, expand-to-reply. |
| Quiz Alerts | `…/quiz-alerts` | List, post. |
| Assignments | `…/assignment-updates` | List, post (due-date / scope / other). |
| Groups | `…/groups`, `…/groups/join`, `…/leave`, `…/delete` | Create, join by code, leave, delete. |

## Not in MVP

- Real-time push (uses HTTP polling; backend has the device-registration
  endpoint for when FCM is wired up).
- File attachments.
- Search across notes.
- Per-class subscriptions / mute toggles.

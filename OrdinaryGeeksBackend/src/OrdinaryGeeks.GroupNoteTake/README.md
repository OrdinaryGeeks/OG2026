# OrdinaryGeeks.GroupNoteTake

Backend module for **GroupNoteTake** — a class/cohort collaboration app
where members share notes, ask each other questions, send heads-ups
about surprise quizzes, and ping each other when assignments change
(due dates, scope, etc.).

> **Stack reminder** (per repo CLAUDE.md): backend is ASP.NET Core 9 +
> EF Core + **SQL Server**, frontend is React/Vite, mobile is **Flutter**.
> Do not propose alternatives.

## Where this lives

| Tier | Folder |
|---|---|
| Backend (this) | [OrdinaryGeeksBackend/src/OrdinaryGeeks.GroupNoteTake/](.) |
| Frontend | [OrdinaryGeeksFrontend/src/sections/groupnotetake/](../../../OrdinaryGeeksFrontend/src/sections/groupnotetake) |
| Mobile | [OrdinaryGeeksMobile/apps/groupnotetake/](../../../OrdinaryGeeksMobile/apps/groupnotetake) |

This is a "section module" as defined in
[ARCHITECTURE.md](../../../ARCHITECTURE.md). Read that first — the
conventions documented there are load-bearing.

## Conventions this module follows

- SQL schema `groupnotetake` (lowercase).
- Migrations history table `__EFMigrationsHistory_GroupNoteTake`.
- URL prefix `/api/groupnotetake/*` (claimed in ARCHITECTURE §5).
- `AddGroupNoteTakeModule(IServiceCollection, IConfiguration)` is the
  only entry point into DI; `Program.cs` calls it once.
- `IUserDataPurger` is registered so the platform admin "delete user"
  flow cleans up GroupNoteTake rows.
- Reads `ConnectionStrings:Default` — does not add a new DB.

## Data model

| Entity | Purpose |
|---|---|
| `StudyGroup` | A class/cohort. Owner + N members. Has a join code. |
| `StudyGroupMembership` | (UserId, GroupId, Role) link rows. |
| `Note` | Shared note inside a group. |
| `Question` + `QuestionReply` | Flat Q&A thread inside a group. |
| `QuizAlert` | "Heads up — surprise quiz" ping. |
| `AssignmentUpdate` | "Assignment changed" ping (due date / scope / other). |
| `DeviceRegistration` | FCM token per user for push fan-out. |

## API surface

All routes require `[Authorize]`. The caller's user id comes from the
JWT `sub` claim via `User.GetUserId()`.

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/groupnotetake/groups` | Groups the caller belongs to. |
| POST | `/api/groupnotetake/groups` | Create a group (caller becomes owner). |
| POST | `/api/groupnotetake/groups/join` | Join an existing group by code. |
| POST | `/api/groupnotetake/groups/{id}/leave` | Leave a group (members only). |
| POST | `/api/groupnotetake/groups/{id}/delete` | Owner-only group delete. |
| GET | `/api/groupnotetake/groups/{id}/members` | List members. |
| GET / POST | `/api/groupnotetake/groups/{id}/notes` | List / create notes. |
| GET | `/api/groupnotetake/groups/{id}/notes/{noteId}` | Single note. |
| POST | `…/notes/{noteId}/edit` | Edit (author or owner). |
| POST | `…/notes/{noteId}/delete` | Delete (author or owner). |
| GET / POST | `/api/groupnotetake/groups/{id}/questions` | List / ask. |
| GET / POST | `…/questions/{qid}/replies` | List / reply. |
| GET / POST | `/api/groupnotetake/groups/{id}/quiz-alerts` | List / post. |
| GET / POST | `/api/groupnotetake/groups/{id}/assignment-updates` | List / post. |
| POST | `/api/groupnotetake/devices` | Register FCM token. |
| POST | `/api/groupnotetake/devices/unregister` | Drop FCM token. |

**Routing note**: every mutating endpoint is `POST` (with sub-segments
like `/edit`, `/delete`, `/leave`, `/unregister` instead of bare
`PUT`/`DELETE` on a resource path). IIS WebDAV on WinHost eats bare
`PUT`/`DELETE` and returns 405 *before* ASP.NET ever sees the request
(ARCHITECTURE §6).

## Generating the initial EF migration

This module ships without a migration so the first developer can pick
up SQL Server tooling on their own machine. From
`OrdinaryGeeksBackend/`:

```powershell
dotnet ef migrations add InitialGroupNoteTake `
    --project src/OrdinaryGeeks.GroupNoteTake `
    --startup-project src/OrdinaryGeeks.Api `
    --context GroupNoteTakeDbContext
```

Apply it with the repo-standard script:

```powershell
./migrate.ps1
```

`migrate.ps1` already includes a `dotnet ef database update` call for
`GroupNoteTakeDbContext` (added alongside this module).

## Push notifications (future)

Quiz alerts and assignment updates are the natural triggers for FCM
fan-out. The `DeviceRegistration` table is in place; controllers do not
push yet (MVP polls). To enable push:

1. Add `IPushSender` to `AddGroupNoteTakeModule` (FCM in prod,
   `LoggingPushSender` in dev — ARCHITECTURE §3).
2. In `QuizAlertsController.Create` and
   `AssignmentUpdatesController.Create`, after `SaveChangesAsync`, query
   `Memberships` for the group, join `DeviceRegistrations` by `UserId`,
   and send to each token.

## Not in MVP

- Real-time chat (no SignalR hub).
- File attachments (no R2 wiring).
- Per-class subscriptions / mute toggles.
- Search across notes.

These can be added without breaking the surface above.

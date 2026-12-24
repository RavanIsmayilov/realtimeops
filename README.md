# RealtimeOps

[![CI](https://github.com/RavanIsmayilov/realtimeops/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/RavanIsmayilov/realtimeops/actions/workflows/ci.yml)

RealtimeOps is a real-time incident coordination platform for engineering teams. A monitoring tool tells you *that* something broke; RealtimeOps is where the team actually works the problem — creating the incident, pulling in responders, assigning tasks, running a runbook, keeping a timeline, chatting in an incident room, and escalating if nobody's acknowledged it yet.

## What it does

- Workspace-scoped incidents with role-based permissions (Owner, Administrator, IncidentCommander, Responder, Observer)
- A full incident lifecycle with validated status transitions, collision-safe incident numbers, and required summaries before you can resolve, close, or cancel
- Live responder presence, an incident chat room, a task board, and an append-only timeline — all kept in sync over SignalR
- Runbooks that snapshot onto an incident so later edits to the template don't retroactively change history
- Escalation policies with ordered, timed levels and background evaluation that won't double-fire even if you're running more than one instance
- In-app, webhook, and email notifications through a durable, retrying delivery pipeline (webhook sending is SSRF-hardened)
- Post-incident reviews, with corrective actions you can turn into tracked tasks
- A dashboard for active incidents, severity/status breakdowns, task health, and ack/resolution timings
- An audit trail covering workspace, membership, incident, task, runbook, escalation, and review changes

## Architecture

This is a fairly standard clean-architecture split. Domain and Application don't know anything about EF Core, SignalR, or ASP.NET Core — Infrastructure, Api, and Web supply all of that.

```mermaid
flowchart LR
    subgraph Clients
        Browser[Browser]
    end

    subgraph Web[RealtimeOps.Web - Blazor Server]
        Pages[Razor components]
        HubClient[SignalR client]
    end

    subgraph Api[RealtimeOps.Api]
        Rest[REST controllers]
        Hub[IncidentHub]
        BG[Background services]
    end

    subgraph Application[RealtimeOps.Application]
        UseCases[Use-case services]
        Rules[Validators / state machines]
    end

    subgraph Infrastructure[RealtimeOps.Infrastructure]
        EF[EF Core / Npgsql]
        Outbox[Outbox + notification delivery]
    end

    subgraph Domain[RealtimeOps.Domain]
        Entities[Entities / domain events]
    end

    DB[(PostgreSQL)]

    Browser -- HTTPS --> Pages
    Pages -- in-process DI --> UseCases
    Browser -- WSS --> Hub
    HubClient -- WSS --> Hub
    Pages --> HubClient
    Rest --> UseCases
    UseCases --> Rules
    UseCases --> EF
    UseCases --> Domain
    EF --> DB
    Outbox --> DB
    BG --> Outbox
    Hub --> BG
```

One thing worth calling out: RealtimeOps.Web talks to the Application layer directly, in-process (it references Application and Infrastructure and shares the same Postgres database as the Api project), instead of round-tripping through the REST API for its own page loads. It still connects to Api's SignalR hub like any other client though, using a JWT it mints itself, because that hub is the one place real-time events actually get broadcast from.

### Solution structure

```
src/
  RealtimeOps.Domain          entities, enums, value objects, state machines, domain events/exceptions
  RealtimeOps.Application     DTOs, use-case services, validators, repository/notification abstractions
  RealtimeOps.Infrastructure  EF Core + Npgsql, Identity, outbox, escalation processing, notifications
  RealtimeOps.Api             REST controllers, SignalR hub, auth, middleware, OpenAPI
  RealtimeOps.Web             Blazor Server UI, SignalR client, theming, state containers
```

### Stack

C# / .NET 10, ASP.NET Core, Blazor Web App (Interactive Server), SignalR, EF Core + Npgsql, ASP.NET Core Identity, JWT for the API, cookies for the Blazor app, FluentValidation, Serilog, Swashbuckle/OpenAPI, the built-in ASP.NET Core rate limiter, `System.Text.Json`.

## Incident lifecycle

```mermaid
stateDiagram-v2
    [*] --> Reported
    Reported --> Investigating
    Investigating --> Identified
    Identified --> Monitoring
    Identified --> Resolved
    Monitoring --> Resolved
    Reported --> Cancelled
    Investigating --> Cancelled
    Identified --> Cancelled
    Monitoring --> Cancelled
    Resolved --> Closed
    Monitoring --> Investigating: rollback
    Monitoring --> Identified: rollback
    Resolved --> Investigating: reopen
    Resolved --> Identified: reopen
    Resolved --> Monitoring: reopen
    Closed --> [*]
    Cancelled --> [*]
```

Resolving needs a resolution summary, closing needs a final summary, cancelling needs a reason. Every transition goes through this state machine and gets written to the timeline. Rolling back from Monitoring or Resolved into an earlier active state is allowed (that's a "reopen") and shows up in the timeline as `IncidentReopened`.

Incident numbers (`INC-2026-000001`) are per-workspace, per-year. Allocating one happens inside a transaction that locks the workspace/year counter row in the same statement that raises it, so two people creating incidents at the same time in the same workspace can't collide, and different workspaces/years never block each other since they're locking different rows.

## Real-time sync

Everything that matters — incident create/update/status/severity, responder join/leave, task and message activity, timeline entries, runbook progress, escalations, notification delivery — gets written to Postgres first and then broadcast over SignalR to three kinds of groups: `workspace:{id}`, `incident:{id}`, `user:{id}`. Group membership is checked at join time, not just at connect time: the hub re-validates workspace/incident access before it lets a connection into a group, and drops it if access goes away later.

Presence and typing go through the exact same group-broadcast path as everything else rather than some separate in-memory-only shortcut, which matters if you ever add a backplane (see below) — presence and typing become multi-instance-correct for free instead of needing their own fix. Presence itself is deliberately not treated as durable business data: it lives in memory with a rolling timeout, never touches the incident/responder tables. Typing indicators aren't persisted at all.

Each incident keeps a monotonically increasing event sequence number, allocated the same way incident numbers are (a `FOR UPDATE` lock, this time on the incident's own counter column), so ordering holds up even when a few responders are writing timeline entries or messages at once. A client that drops its connection can ask for everything after the last sequence it saw (`GET /api/v1/incidents/{id}/timeline/since/{sequence}`) — SignalR delivery is best-effort, the database row is the actual source of truth.

**Running more than one instance needs a SignalR backplane.** Without one, a user connected to instance A will never see a broadcast that instance B produced — that's a deployment requirement, not a bug. The hub is written against SignalR's backplane abstraction so a Redis backplane (`AddStackExchangeRedis()`) can be dropped in later through configuration alone, no hub code changes needed. It's not wired up by default here, to keep a single-instance deployment dependency-light — `appsettings.json` has a `SignalRBackplane` section as a placeholder for when it's needed.

```mermaid
sequenceDiagram
    participant U as Responder (browser)
    participant W as RealtimeOps.Web
    participant A as RealtimeOps.Api
    participant DB as PostgreSQL

    U->>W: Change incident status
    W->>DB: Update incident + timeline event + outbox row (one transaction)
    DB-->>W: Committed
    W-->>U: Optimistic UI update
    Note over A,DB: Outbox processor polls with SELECT ... FOR UPDATE SKIP LOCKED
    A->>DB: Claim due outbox rows
    A->>A: Broadcast to workspace:/incident: groups
    A-->>U: SignalR event (if still connected)
    U->>A: On reconnect, GET /timeline/since/{sequence}
    A->>DB: Read authoritative state
    A-->>U: Missed events
```

## Tasks and runbooks

Tasks move through `Open → InProgress → Blocked/Cancelled → Completed`. Blocking or cancelling a task needs a reason. Reopening a completed one is fine. Creation and completion are timeline events and get pushed to the task board live.

Attaching a runbook to an incident snapshots it — name, description, every step — at that point in time. If someone edits the reusable runbook afterward, incidents that already attached it keep the old version. Each attached step can be assigned, started, completed, skipped (reason required), or reopened, and the panel shows overall progress as a percentage.

## Escalations

A policy is an ordered list of levels, each with a delay (from incident creation or from the previous level), a target team and/or set of roles, some notification channels, and a repeat setting. As soon as an incident is created, its matching policy's schedule gets computed and written to the database as `EscalationOccurrence` rows — not just an in-memory timer that forgets everything on restart.

A background worker polls for due occurrences and claims a batch like this:

```sql
SELECT id FROM escalation_occurrences
WHERE status = 0 AND due_at_utc <= now()
ORDER BY due_at_utc
LIMIT @batchSize
FOR UPDATE SKIP LOCKED
```

`SKIP LOCKED` is the part that actually prevents double-firing when more than one instance is running the evaluator (both Api and Web do): a row another instance already has locked just doesn't show up for this query, so two workers can never grab the same occurrence. Acknowledging an incident (leaving `Reported`) cancels its pending escalations, and so does resolving, cancelling, or closing it.

## Outbox

SignalR broadcasts, transactional emails, and escalation side-effects go into an `OutboxMessage` row in the same transaction as whatever business change caused them. If the incident update commits, the outbox row describing its broadcast commits with it — there's no window where one happens without the other. A background processor claims and delivers them:

```sql
SELECT id FROM outbox_messages
WHERE status = 0 OR (status = 3 AND (next_attempt_at_utc IS NULL OR next_attempt_at_utc <= now()))
ORDER BY created_at_utc
LIMIT @batchSize
FOR UPDATE SKIP LOCKED
```

Same idea as escalations: two instances polling at once just get disjoint rows, no extra coordination needed. Failed messages retry with exponential backoff and jitter up to a configurable attempt limit, then get dead-lettered. Anything stuck `Processing` past its lock expiry (a crash mid-flight, say) gets reset to `Pending` on the next sweep. Shutdown finishes whatever batch is in flight before it actually stops.

Webhook/email/in-app fan-out for specific incident events (escalation fired, task assigned, etc.) lives in its own `NotificationDelivery` table with the same idempotency-key/attempt-count/backoff/dead-letter shape, drained by the same kind of `SKIP LOCKED` loop. Webhook destinations get validated before every send — http/https only, no embedded credentials, DNS resolved and checked against loopback/private/link-local/reserved/multicast/cloud-metadata ranges, and the connection is pinned to that exact resolved address (via a custom `SocketsHttpHandler.ConnectCallback`) instead of re-resolving at connect time, which is what actually closes the DNS-rebinding hole. Redirects are capped and re-validated on each hop. Deliveries are HMAC-signed and carry an idempotency key; a webhook failing never blocks the actual incident operation.

## Post-incident reviews

Once an incident is Resolved or Closed you can open a review: executive summary, customer impact, detection/response analysis, a root-cause writeup (a human writes this — nothing here claims to auto-detect root cause), what went well/poorly, an owner, a due date, a status that moves `NotStarted → Draft → InReview → Completed`. Corrective actions can be turned into ordinary incident tasks in one click.

## Auth and permissions

Api hands out JWTs (`/api/v1/auth/login`) for programmatic/Swagger access. Web authenticates its own users with an Identity cookie, sharing the same user store (same database) so credentials work the same way in both places. Workspace membership is one role — Owner, Administrator, IncidentCommander, Responder, Observer — mapped to a fixed permission set in one place (`RealtimeOps.Application.Common.Security.RolePermissions`) that every use-case service checks. Every workspace-scoped query and every SignalR group join re-checks membership and permissions itself, not just at login — tenant isolation happens at the point you actually touch data.

## Getting it running

1. Spin up Postgres and create a database/role (see `.env.example`).
2. Copy `appsettings.Development.json.example` to `appsettings.Development.json` in both `RealtimeOps.Api` and `RealtimeOps.Web`, and fill in the connection string plus a `Jwt:SigningKey` (32+ chars). Both projects need **the same** signing key, since Web mints its own token to talk to Api's hub.
3. Create the tables:
   ```
   dotnet tool restore
   dotnet ef database update --project src/RealtimeOps.Infrastructure --startup-project src/RealtimeOps.Api
   ```
4. Seed some fictional data (nothing is created automatically otherwise):
   ```
   dotnet run --project src/RealtimeOps.Api -- seed
   ```
5. Run both projects:
   ```
   dotnet run --project src/RealtimeOps.Api
   dotnet run --project src/RealtimeOps.Web
   ```

Api serves Swagger at `/swagger` in Development, and health/readiness at `/api/v1/health` and `/api/v1/ready`.

## Try it out

1. Sign in with the seeded account (`avery.chen@example.com` / `DevPassword!1`, workspace **Northwind Operations**).
2. Create an incident — an API Gateway latency spike, SEV1. This allocates the incident number, makes you the initial commander, logs the `IncidentCreated` timeline entry, and schedules whatever escalation policy matches.
3. From the command center: add a responder, create some tasks, attach the "API Gateway Elevated Latency" runbook, post a message. Anyone else connected sees it all within a second.
4. Walk the status through `Investigating → Identified → Monitoring → Resolved` (with a resolution summary) and then `Closed` (with a final summary).
5. Open the post-incident review for it, fill in the analysis, add a corrective action, convert it to a task.

## Running it on a Windows server

`deploy/windows` has PowerShell scripts that prepare IIS, install a release, go back to the old one when the new one isn't healthy, and show why a site doesn't work. `azure-pipelines.yml` uses the same scripts to deploy to test and, after an approval, to production. See [docs/windows-server.md](docs/windows-server.md).

GitHub Actions runs all of it on a Windows server with IIS on every push, including a broken release that has to be rolled back.

## A few notes on how it's built

- Web calling Application in-process while SignalR stays cross-process is a deliberate split — keeps page loads fast without a second HTTP hop, but keeps one real hub everyone connects to.
- Optimistic concurrency uses Postgres's own `xmin` system column instead of a hand-maintained version counter, since the database is already tracking that for you.
- There are two separate durable queues on purpose: `OutboxMessage` for cross-cutting stuff (broadcasts, transactional email, escalation signals), `NotificationDelivery` for the fan-out of one event to specific recipients/channels, because that needs its own idempotency key and delivery history per recipient.
- No MediatR, no generic repository layer — use-case services just take `IApplicationDbContext` directly. Fewer moving parts felt like the right call at this size.

## Known limitations

- No SignalR backplane by default — see the multi-instance note above.
- Presence lives in memory per process, so without a backplane, "who's online" only reflects people connected to that same instance.
- Not every single button click in the Blazor UI surfaces a permission/validation error as a toast — the initial page load path is covered, individual actions less consistently.
- Root cause is always a human-written field. Nothing here infers it.

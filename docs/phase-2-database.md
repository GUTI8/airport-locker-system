# Phase 2 – Database

**Status:** ✅ Done (21 Dec 2026)
**Goal:** run PostgreSQL in Docker, connect the domain to it with EF Core, and learn to query it efficiently.
**Result:** 93 tests passing (unit + integration), the 36-locker wall seeded by a migration, CI green.

---

## What I built

| Step | What |
|---|---|
| 2.1 | Installed Docker Desktop (Apple silicon), ran my first container |
| 2.2 | PostgreSQL 17 in Docker Compose with a named volume; password kept in `.env` (git-ignored) |
| 2.3 | EF Core 10 + Npgsql: `LockerSystemDbContext`, mapping rules, dependency injection, connection string in user secrets |
| 2.4 | `dotnet ef` as a local tool, first migration `InitialCreate`, 36 lockers seeded |
| 2.5 | `LockerWallQueries` (admin wall + availability) and integration tests with Testcontainers proving change tracking, `AsNoTracking`, N+1 and projections |

## How the pieces fit

```mermaid
flowchart LR
    Api["LockerSystem.Api<br/>(startup, user secrets)"] -->|AddInfrastructure| Infra["LockerSystem.Infrastructure"]
    Infra --> Ctx["LockerSystemDbContext<br/>+ mapping configurations"]
    Ctx -->|Npgsql / EF Core| PG[("PostgreSQL 17<br/>in Docker")]
    PG --- Vol[["volume: locker-db-data"]]
    Tests["Infrastructure.Tests"] -->|Testcontainers| TPG[("throwaway PostgreSQL<br/>per test run")]
```

## The database (from the generated SQL)

- **lockers**: `Number` (primary key), `Size` and `Status` stored as text
- **rentals**: `Id` (uuid, primary key), `LockerNumber` (foreign key → lockers), `StartedAt` / `EndedAt` (timestamp with time zone, UTC), `AmountPaid` numeric(10,2), `PinHash` varchar(200), `FailedPinAttempts`
- **Foreign key is `ON DELETE RESTRICT`**: deleting a locker can never wipe its rental history
- **Index** on `rentals.LockerNumber` for the History tab
- **The wall:** 101–108 Oversize; 201–228 in 7 columns of Large, Medium, Small, Small

---

## Concepts I learned

### Docker
| Concept | In one sentence |
|---|---|
| **Image vs container** | Image = the recipe / the C# class; container = the cake / an object created from it. |
| **Docker Hub** | The online library of official images (postgres, redis…). |
| **Port mapping** | `"5432:5432"` connects my Mac's port to the container's port, so `localhost:5432` reaches the database. |
| **Environment variables** | Settings handed to a program at start-up (`POSTGRES_USER`, `POSTGRES_PASSWORD`). |
| **Volume** | Storage outside the container; deleting the container keeps the data. |
| **Docker Compose** | All the settings written once in `compose.yaml`; `docker compose up -d` starts everything. |
| **Pin versions** | `postgres:17`, never `latest`, so a surprise upgrade can't break the data. |

### EF Core
| Concept | In one sentence |
|---|---|
| **ORM** | Translates between C# objects and database tables, and writes the SQL for me. |
| **DbContext** | A session with the database: knows the mappings, tracks loaded objects, saves changes. |
| **Provider** | Teaches EF Core one database's dialect (Npgsql for PostgreSQL). |
| **Mapping configuration** | Explicit rules per class: keys, enums as text, money precision, relationships. |
| **Primary / foreign key / index** | Unique row ID / a column pointing to another table / a lookup shortcut for fast searches. |
| **Store UTC, display local** | Times are saved in UTC; screens convert to Adelaide (+10:30) or anywhere else. |
| **Migration** | A versioned, committed C# file that changes the database; `Up` applies, `Down` undoes. |
| **`__EFMigrationsHistory`** | The table that records which migrations already ran, so each runs once. |
| **Seed data** | Data the app needs from day one (the physical locker wall), added via `HasData`. |
| **Runtime vs design-time model** | `context.Model` is slimmed down for speed; seed data lives in the design-time model. |

### Querying efficiently (#7 on my interview list)
| Concept | In one sentence |
|---|---|
| **Change tracking** | EF snapshots loaded entities and writes only what changed at `SaveChanges`; no "update" call needed. |
| **AsNoTracking** | For read-only queries: faster, less memory, but changes are never saved. |
| **N+1 problem** | One query for a list plus one per item (37 trips instead of 1); fix with a single query. |
| **Projection (`Select`)** | Read only the needed columns into a small type; projections are never tracked. |
| **GroupBy / Count in SQL** | Let the database do the counting so only a few rows come back. |
| **Interceptor** | A hook EF calls on every command; I used one to count queries. |

### .NET and testing
| Concept | In one sentence |
|---|---|
| **Dependency injection lifetimes (#2)** | Singleton (one per app), Scoped (one per request), Transient (every time). |
| **Captive dependency** | A singleton must never hold a scoped service; it would keep one request's DbContext forever. |
| **User secrets** | Development secrets stored outside the project folder, so they can't be committed. |
| **Local tools** | `dotnet-ef` pinned in `.config/dotnet-tools.json`, so everyone uses the same version. |
| **Integration test** | Tests real pieces together (code + database), slower than unit tests. |
| **Testcontainers** | Starts a throwaway PostgreSQL per test run and deletes it afterwards. |
| **Test isolation** | Tests sharing a database use different lockers, so they never depend on each other. |
| **Scope** | A variable declared inside `{ }` only exists inside those braces. |

---

## Commands

### Docker
```bash
docker run hello-world          # first container
docker ps / docker ps -a        # running / all containers
docker images                   # downloaded images
docker container prune          # delete stopped containers
docker compose up -d            # start the database in the background
docker compose ps               # status (wait for "healthy")
docker compose logs db          # the database's own messages
docker compose down             # delete containers, KEEP the data
docker compose down -v          # ⚠️ also delete the volume = all data gone
```

### Secrets
```bash
dotnet user-secrets init --project src/LockerSystem.Api
dotnet user-secrets set "ConnectionStrings:LockerDb" "Host=localhost;Port=5432;Database=lockersystem;Username=locker;Password=..." --project src/LockerSystem.Api
dotnet user-secrets list --project src/LockerSystem.Api
```

### EF Core
```bash
dotnet new tool-manifest
dotnet tool install dotnet-ef --version 10.0.11

dotnet ef migrations add <Name> \
  --project src/LockerSystem.Infrastructure \
  --startup-project src/LockerSystem.Api \
  --output-dir Persistence/Migrations

dotnet ef database update \
  --project src/LockerSystem.Infrastructure \
  --startup-project src/LockerSystem.Api
```

### Useful test commands
```bash
dotnet test --filter "FullyQualifiedName~Show_the_sql" --logger "console;verbosity=detailed"
```

### SQL in Rider
```sql
SELECT "Number", "Size", "Status" FROM lockers ORDER BY "Number";   -- capital-letter columns need "quotes"
SELECT * FROM "__EFMigrationsHistory";
```

---

## Problems I hit (and what they taught me)

1. **Staged an old version of a file.** `compose.yaml` showed as both staged and modified.
   → *`git add` takes a snapshot at that moment; run it again after editing.*
2. **EF Core chose `ON DELETE CASCADE` by default.** Deleting a locker would have erased its rental history and revenue.
   → *Always read the SQL the ORM generates; defaults don't know my business rules. Fixed with `DeleteBehavior.Restrict` and a test.*
3. **Rider showed stale test output** (same 362 ms, still CASCADE) after the fix.
   → *When results contradict each other, rebuild or use the terminal; the terminal is the source of truth.*
4. **A scary red "fail" during the first `database update`.** It was EF checking for a history table that didn't exist yet.
   → *Read the whole log; the last line ("Done.") tells you the outcome.*
5. **Seed tests failed with "not stored in the read-optimized model".** The helper used the runtime model.
   → *Read error messages slowly: it named the fix (`IDesignTimeModel`). Check whether a test fails because of setup or because of what it checks.*
6. **Exercise test read the wrong numbers** (row count instead of available count, `Single` on 14 matches, compared a size to a number, forgot `SaveChangesAsync`).
   → *Say exactly which number should change and why, then check the code reads that number.*

---

## Next: Phase 3 – Web API

Endpoints for renting, re-opening and paying the balance; validation and global error handling;
the PIN lockout wired to the locker; and #2 DI lifetimes, #4 middleware order and #11 API versioning.

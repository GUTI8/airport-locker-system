# Phase 3 – Web API

**Status:** ✅ Done (28 Dec 2026)
**Goal:** expose the kiosk's whole customer journey as a versioned, validated, well-tested HTTP API.
**Result:** 133 tests passing across 5 test projects (unit, integration and API), CI green.

---

## What I built

| Step | What |
|---|---|
| 3.1 | Application layer: `RentLockerHandler` use case, ports (`ILockerRepository`, `IRentalRepository`, `IUnitOfWork`), `TimeProvider`, `Application.Tests` with in-memory fakes |
| 3.2 | EF Core repositories and unit of work in Infrastructure, with integration tests (incl. an end-to-end rent) |
| 3.3 | First endpoints (`POST /rentals`, `GET /lockers/availability`), `Program.cs` as the composition root, `.http` file in Rider |
| 3.4 | Request validation, `GlobalExceptionHandler` + ProblemDetails, middleware order, `Api.Tests` with `WebApplicationFactory` |
| 3.5 | Re-open flow: PIN check, 3-attempt lockout wired to `Locker.Block()`, amount owed (Result pattern) |
| 3.6 | Pay balance and finish rental; shared `RentalAccessChecker` (refactor); fail-fast DI validation |
| 3.7 | URL path API versioning (Asp.Versioning), v1 and v2 side by side, contract test |

## How a request flows

```mermaid
flowchart TB
    Kiosk["Kiosk screen"] -->|"POST /api/v1/rentals"| MW
    subgraph MW["Middleware pipeline (in order)"]
        EH["UseExceptionHandler"] --> HTTPS["UseHttpsRedirection"] --> AUTHZ["UseAuthorization"]
    end
    AUTHZ --> C["RentalsController<br/>(thin: HTTP ↔ command)"]
    C --> H["Use case handler<br/>(Application)"]
    H --> D["Domain rules<br/>Locker, Rental, Pin, ChargeCalculator"]
    H --> R["Repositories + unit of work<br/>(Infrastructure, EF Core)"]
    R --> DB[("PostgreSQL")]
```

## The API (v1)

| Method | Route | Kiosk screen | Success | Other answers |
|---|---|---|---|---|
| GET | `/api/v1/lockers/availability` | 4 · Size | 200 list per size | |
| POST | `/api/v1/rentals` | 5–7 · Rent | 201 locker number, charge, paid until | 400 bad input · 409 no locker free |
| POST | `/api/v1/rentals/reopen` | R1–R2 · Number + PIN | 200 amount owed | 403 wrong PIN (+ attemptsLeft) · 423 blocked · 404 no rental |
| POST | `/api/v1/rentals/pay` | R3 · Pay | 200 amount paid, total paid | 403 · 423 · 404 |
| POST | `/api/v1/rentals/finish` | R4 · I'm finished | 204 No Content | 409 balance owing · 403 · 423 · 404 |
| GET | `/api/v2/lockers/availability` | (v2 shape) | 200 `{ sizes, totalAvailable }` | |

"Keep my locker" needs no endpoint: the rental simply stays active.

---

## Concepts I learned

### Architecture
| Concept | In one sentence |
|---|---|
| **Use case (Application layer)** | Coordinates the steps of one user action; the Domain holds the rules. |
| **Ports** | Interfaces the Application defines (repositories, unit of work) so it never depends on EF Core. |
| **Repository** | A collection-like object for loading and storing entities. |
| **Unit of work** | Saves all changes of one use case together, in one transaction (locker + rental never get out of step). |
| **Composition root** | `Program.cs`: the one place where every interface is matched to an implementation and a lifetime. |
| **Thin controllers** | Controllers only translate HTTP ↔ commands; rules stay testable, reusable and in one place. |
| **API contract** | Separate request/response types, so internal code can change without breaking clients. |
| **Refactoring** | Changing structure without changing behaviour, with tests as the safety net (`RentalAccessChecker`). |

### Dependency injection (#2)
| Lifetime | One per… | Used for |
|---|---|---|
| **Singleton** | whole app | `Pbkdf2PinHasher`, `ChargeCalculator`, `TimeProvider.System` |
| **Scoped** | request | `DbContext`, repositories, unit of work, use case handlers, `LockerWallQueries` |
| **Transient** | every time asked | small, cheap objects |

- **Rule:** a service may only depend on services that live at least as long as it does.
- **Captive dependency:** a singleton holding a scoped `DbContext` would reuse a disposed, non-thread-safe context across requests. I triggered it on purpose and saw startup refuse it.
- **Fail fast:** `ValidateScopes` + `ValidateOnBuild` in **every** environment, so a missing registration stops the app at startup instead of causing 500s.

### HTTP
| Concept | In one sentence |
|---|---|
| **Methods** | `GET` reads; `POST` does or creates something. |
| **Status codes** | 200 OK, 201 Created, 204 No Content, 400 Bad Request, 403 Forbidden, 404 Not Found, 409 Conflict, 423 Locked, 500 Internal Server Error. |
| **ProblemDetails** | The web standard (RFC 9457) for error bodies: `type`, `title`, `status`, `detail`, `traceId`, plus custom fields like `attemptsLeft`. |
| **Stateless** | The API remembers nothing between requests, so pay and finish ask for the PIN again. |
| **Never trust the client with money** | Pay sends only locker + PIN; the server works out the amount. |

### Middleware (#4)
- Middleware runs **in registration order on the way in** and **reverse order on the way out** (the onion; I printed A-before, B-before, B-after, A-after).
- `UseExceptionHandler` goes **first**, so it wraps everything.
- `UseAuthentication` must come **before** `UseAuthorization`, or every request looks anonymous (Phase 7).

### Errors and validation
| Concept | In one sentence |
|---|---|
| **Validation at the door** | `[Required]`, `[RegularExpression("^[0-9]{6}$")]`, `[Range]`: bad input gets 400 before my code runs. |
| **Nullable enums for required input** | `LockerSize?` + `[Required]`, otherwise a missing size silently becomes `Small`. |
| **`allowIntegerValues: false`** | Enums must be sent as names; `"size": 3` is rejected. |
| **Defence in depth** | The API validates for friendly messages; the Domain still refuses invalid values. |
| **Result pattern vs exceptions** | Expected outcomes (wrong PIN, blocked) are returned as data; unusual situations (no rental, balance owing) are exceptions. |
| **Specific exceptions** | `BalanceOwingException` instead of mapping every `InvalidOperationException` to 409, which would hide real bugs. |
| **Hide internals on 500** | The client gets "Something went wrong" + `traceId`; the real error goes to the logs. |

### API versioning (#11)
| Concept | In one sentence |
|---|---|
| **Why** | Old and updated kiosks must both keep working. |
| **Breaking changes** | Rename/remove a field, change a type or shape, make an input required → new version. Adding endpoints or optional fields → no new version. |
| **Strategies** | URL path (chosen), query string, header, media type. |
| **Version from day one** | Adding `/v1` later would itself break every client. |
| **Side by side** | `LockersController` (v1) and `LockersV2Controller` (v2) share the same query underneath. |
| **Contract test** | A test that pins v1's shape so it can never change by accident. |
| **`api-supported-versions`** | A response header that tells clients which versions exist. |

### Testing
| Kind | Example | Speed | What it proves |
|---|---|---|---|
| **Unit** | `RentLockerHandlerTests` with fakes and a frozen clock | ms | Rules and steps, including "20 hours later" |
| **Integration** | `RepositoryTests` with Testcontainers | seconds | EF Core + SQL really work |
| **API** | `RentalsApiTests` with `WebApplicationFactory` | seconds | Routing, validation, status codes, whole journey |

- **`UseEnvironment("Testing")`** keeps API tests away from my user secrets and development database.
- **Each test rents its own locker**, so tests never depend on each other.

---

## Problems I hit (and what they taught me)

1. **Rider's `.http` file couldn't read `{{LockerSystem.Api_HostAddress}}`**: a dot in a variable name means "look inside" in Rider.
   → *Use a simple name (`@host`). Tools differ; the error pointed at exactly where Rider stopped reading.*
2. **"Connection refused"**: the API wasn't running (or the port didn't match).
   → *A `.http` file only sends requests; something must be listening on that port.*
3. **Misread the onion experiment**: two requests' log lines were interleaved.
   → *Find where one request starts and ends before drawing conclusions (correlation IDs in Phase 9).*
4. **Rider warned "UPDATE without WHERE"**.
   → *Always run a `SELECT` with the same `WHERE` first; never update every row by accident.*
5. **9 API tests failed with 500 after a refactor**: `RentalAccessChecker` wasn't registered in DI, so the controller couldn't be built.
   → *When everything is 500, check the logs; added fail-fast DI validation so this now stops the app at startup.*
6. **Pay and finish returned 423**: the locker was still blocked from an earlier experiment.
   → *Reset development data between experiments; the shared PIN check correctly blocks every action.*
7. **NuGet "Unable to find package … 10.2.3"**.
   → *Read the first error; NuGet even suggested the nearest real version (10.2.1).*
8. **Exercise tests that tested the wrong thing**: called `_pay` in a "finishing" test; wrote a "20 hours later" test as an API test (real clock); copied v1 expectations into a v2 test.
   → *Read the test name, then the Act line, then every Assert: do they all match the new story?*

---

## Interview sound bites

> "Controllers are thin: they translate HTTP into commands for use-case handlers. Business rules
> live in the domain, so they're unit-tested without HTTP and reused by any entry point."

> "I register handlers and repositories as scoped and stateless services as singletons, and I enable
> ValidateScopes and ValidateOnBuild in every environment so captive dependencies and missing
> registrations fail at startup."

> "The exception handler is the first middleware so it wraps everything. Errors follow ProblemDetails:
> validation gives 400, business conflicts 409, a wrong PIN 403 with attempts left, a blocked locker 423,
> and unexpected errors 500 without leaking internals."

> "Expected outcomes like a wrong PIN are returned with the Result pattern; exceptions are for unusual
> cases. The server always calculates the amount to pay; the client never sends money values."

> "I version from day one with URL path versioning. Only breaking changes get a new version, versions
> run side by side, and a contract test pins the old version's shape."

## Known issue carried forward

- **Concurrency:** two kiosks could rent the same locker at the same moment (double booking).
  Planned fix in Phase 8: optimistic concurrency.

## Next: Phase 4 – Hardware & payments

A fake lock controller and ticket printer, Stripe test-mode payments behind interfaces, email/SMS
receipts, retries and timeouts — and #1 async/await internals and #9 the circuit breaker.

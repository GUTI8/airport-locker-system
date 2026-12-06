# CLAUDE.md – notes for Claude

## About me
Junior .NET developer, learning while building this portfolio project.
Teach step by step: explain the concept first, then the code, then give me
a small exercise. Use plain English. I use Rider on a Mac (M1 Pro).

## Project
Airport self-service luggage locker system: touch-screen kiosk (rent and
re-open lockers) plus an admin area for staff.

## Tech
C#, .NET 10 (LTS), ASP.NET Core Web API (controllers), Blazor (kiosk + admin),
EF Core, PostgreSQL in Docker, xUnit, GitHub Actions.

## Architecture (Clean Architecture)
- Domain: business rules, no dependencies
- Application: use cases, depends on Domain
- Infrastructure: database, payments, hardware; depends on Application
- Api: entry point; depends on Application + Infrastructure
  Inner layers must never reference outer layers.

## Business rules
- Sizes and price per 24 h (AUD): Small 12, Medium 16, Large 20, Oversize 25
- First 24 h paid when renting; extra days paid on pickup
- Grace period at pickup (applied once), configurable by the manager
- 6-digit PIN, stored hashed; 3 wrong attempts block the locker
- Re-opening: customer chooses to finish the rental or keep the locker

## Commands
- Build: `dotnet build`
- Test: `dotnet test`

## Conventions
- One feature branch + pull request per step; small commits
- Commit messages: short, present tense ("Add locker size enum")
- Every business rule gets a unit test
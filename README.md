# Airport Locker System
![CI](https://github.com/GUTI8/airport-locker-system/actions/workflows/ci.yml/badge.svg)

A self-service luggage locker system for airports and other busy travel hubs.
Passengers rent and re-open lockers on a touch-screen kiosk; 
staff manage lockers, payments and revenue in an admin area.

> 🚧 Work in progress: built step by step as a learning and portfolio project.

## Features (planned)
- Kiosk in 9 languages: rent a Small, Medium, Large or Oversize locker
  (bikes, golf bags, surfboards)
- Pay the first 24 hours up front, pay extra days on pickup
- 6-digit PIN, blocked after 3 wrong attempts
- Receipt by printed ticket, SMS or email
- Admin area: live locker wall, unlock/allocate/disable, history,
  monthly revenue, audit log

## Tech stack
C# · .NET 10 · ASP.NET Core Web API · Blazor · EF Core · PostgreSQL ·
Docker · xUnit · GitHub Actions

## Project structure
| Project | Purpose |
|---|---|
| `src/LockerSystem.Domain` | Business rules (lockers, rentals, pricing) |
| `src/LockerSystem.Application` | Use cases (rent, re-open, pay) |
| `src/LockerSystem.Infrastructure` | Database, payments, hardware |
| `src/LockerSystem.Api` | Web API used by the kiosk and admin apps |
| `tests/LockerSystem.Domain.Tests` | Unit tests |

## Run it locally
Requires the .NET 10 SDK.

    dotnet build
    dotnet test
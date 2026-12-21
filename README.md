# TixHub

TixHub is an event-ticketing backend (HTTP API only), built for the System Design course. Organizers create venues and events, customers browse events and buy seats, and gate staff check tickets at the door.

Built with .NET 10, ASP.NET Core Minimal APIs, EF Core and SQL Server.

## Run the whole system

Requirements: Docker Desktop.

```bash
docker compose up -d --build
```

- API: http://localhost:5090 (health check: http://localhost:5090/health)
- OpenAPI document: http://localhost:5090/openapi/v1.json
- Payment gateway simulator: http://localhost:5101
- Messaging provider simulator: http://localhost:5102
- SQL Server: `localhost,1434` (user `sa`, development password in `docker-compose.yml`)

The API creates its database tables on startup and seeds a development administrator (`admin@tixhub.local` / `Admin123!`, from `appsettings.Development.json`). These credentials are for local development only.

Stop everything with `docker compose down`. Add `-v` to also delete the database.

## Try the API

`TixHub.Api/TixHub.Api.http` holds a numbered collection of requests (Visual Studio or the VS Code REST Client) that walks through every feature, including the expected status code of each request. Run them in order: later requests reuse tokens and IDs from earlier ones.

Each simulator has its own collection: `TixHub.Simulators.Payment/TixHub.Simulators.Payment.http` and `TixHub.Simulators.Messaging/TixHub.Simulators.Messaging.http`. Their answers are random on purpose (delays, declines, errors), as described in ADR-0011.

To see a reservation end (BR-2) without waiting 10 minutes, move its end time into the past; within 5 seconds the expiry job frees its seats:

```bash
docker exec tixhub-sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "TixHub_Dev_Pass123!" -d TixHub -Q "UPDATE booking.Orders SET ExpiresAtUtc = DATEADD(minute, -1, SYSUTCDATETIME()) WHERE Status = 'PendingPayment'"
```

## Run the tests

```bash
dotnet test
```

| Project | What it proves | Needs Docker |
|---|---|---|
| `TixHub.Modules.Catalog.UnitTests` | Domain rules of venues and events | No |
| `TixHub.Modules.Booking.UnitTests` | Domain rules of orders and reservations | No |
| `TixHub.Api.IntegrationTests` | Acceptance criteria through the real API and SQL Server (Testcontainers), security negative tests, concurrency conflicts, 100 parallel reservations of one seat (NFR-2) | Yes |
| `TixHub.ArchitectureTests` | Modules stay separated (NFR-12) | No |

## Architecture

A modular monolith (ADR-0002). Each module owns its own database schema and `DbContext`; other modules reach it only through its `Contracts` project (ADR-0008).

| Project | Role |
|---|---|
| `TixHub.Api` | Host: startup, authentication, error handling |
| `TixHub.Modules.Identity` | Users, roles, JWT sign-in (schema `identity`) |
| `TixHub.Modules.Identity.Contracts` | What other modules may use from Identity |
| `TixHub.Modules.Catalog` | Venues, events, ticket categories, event discovery (schema `catalog`) |
| `TixHub.Modules.Catalog.Contracts` | What other modules may use from Catalog: seats and prices for sale |
| `TixHub.Modules.Booking` | Reservations and orders (schema `booking`) |
| `TixHub.Modules.Booking.Contracts` | What other modules may use from Booking: which seats are taken |
| `TixHub.SharedKernel` | Small shared types such as `DomainException` |
| `TixHub.Simulators.Payment` | Stand-in for the external payment gateway: charges and refunds (ADR-0011) |
| `TixHub.Simulators.Messaging` | Stand-in for the external email and SMS provider (ADR-0011) |

Inside a module, each endpoint is a vertical slice in `Features/<Name>/<Name>.cs` (ADR-0001, ADR-0004). Business rules live in the domain classes and throw `DomainException`, which the API returns as 400 (ADR-0005).

## Endpoints

| Method | Path | Who |
|---|---|---|
| POST | `/api/identity/register` | Anyone |
| POST | `/api/identity/login` | Anyone |
| GET | `/api/identity/me` | Signed in |
| POST | `/api/identity/users/{userId}/roles` | Administrator |
| POST | `/api/catalog/venues` | Organizer |
| GET | `/api/catalog/venues/{venueId}` | The venue's organizer |
| PUT | `/api/catalog/venues/{venueId}/layout` | The venue's organizer |
| POST | `/api/catalog/events` | Organizer, at one of their venues |
| PUT | `/api/catalog/events/{eventId}` | The event's organizer |
| PUT | `/api/catalog/events/{eventId}/ticket-categories` | The event's organizer |
| POST | `/api/catalog/events/{eventId}/publish` | The event's organizer |
| POST | `/api/catalog/events/{eventId}/gate-staff` | The event's organizer |
| GET | `/api/catalog/events` | Anyone |
| GET | `/api/catalog/events/{eventId}` | Anyone |
| GET | `/api/catalog/events/{eventId}/seats` | Anyone |
| POST | `/api/booking/orders` | Customer (reserves seats for 10 minutes) |
| GET | `/api/booking/orders/{orderId}` | The order's customer |
| POST | `/api/booking/orders/{orderId}/release` | The order's customer |

## Features and pull requests

| Feature | User stories | Pull requests |
|---|---|---|
| F1 Accounts and roles | US-1.1, US-1.2 | Commits on `main` before PRs were introduced |
| | US-1.3 | #5 |
| F2 Venue management | US-2.1 | Commits on `main` before PRs were introduced |
| | US-2.2 | #1, #2 (unit tests) |
| | US-2.3 | #4 |
| F3 Event management | US-3.1 | #3 |
| | US-3.2 – US-3.5 | #4 |
| F4 Event discovery | US-4.1 – US-4.3 | #6 |
| M1 non-functional requirements | NFR-9, NFR-11, NFR-12 | #7 |
| External system simulators | Payment gateway, messaging provider | #9 |
| F5 Seat reservation | US-5.1 – US-5.3, NFR-2, NFR-3 | #10 |

## Milestones

| Milestone | Features | Status |
|---|---|---|
| M1 — Catalog | F1, F2, F3, F4 | Done |
| M2 — Buying tickets | F5, F6, F7 (without PDF) | In progress |
| M3 — Delivery and reporting | F7 (PDF), F11, F12 | Planned |
| M4 — Cancellations and scale | F8, F9, F10 | Planned |
| M5 — Event day (optional) | F13 | Planned |

## Architecture decision records

| ADR | Decision |
|---|---|
| [0001](docs/adr/0001-minimal-api.md) | Minimal APIs |
| [0002](docs/adr/0002-modular-monolith.md) | Modular monolith |
| [0003](docs/adr/0003-simple-identity-with-jwt.md) | Simple identity with JWT |
| [0004](docs/adr/0004-no-mediator.md) | No mediator library |
| [0005](docs/adr/0005-domain-exceptions.md) | Domain exceptions become 400 Problem Details |
| [0006](docs/adr/0006-event-state-machine.md) | Event state machine |
| [0007](docs/adr/0007-background-jobs.md) | Polling background service for sales |
| [0008](docs/adr/0008-module-contracts.md) | Modules talk through Contracts interfaces |
| [0009](docs/adr/0009-integration-tests-with-testcontainers.md) | Integration tests with Testcontainers |
| [0010](docs/adr/0010-optimistic-concurrency.md) | Optimistic concurrency with a version token |
| [0011](docs/adr/0011-external-system-simulators.md) | Simulators for the payment gateway and the messaging provider |
| [0012](docs/adr/0012-reservation-is-a-pending-order.md) | A reservation is an order waiting for payment |
| [0013](docs/adr/0013-seat-claims-and-customer-lock.md) | A primary key keeps seats unique; a database lock enforces the per-customer limit |
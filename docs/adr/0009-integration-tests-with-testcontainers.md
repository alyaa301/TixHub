# 9. Integration tests run against SQL Server in Testcontainers

## Status
Accepted

## Context
SRS §7.1 asks for "Testcontainers integration tests". Some acceptance criteria can only be proved through the real API and a real database, for example "Draft and cancelled events never appear in customer lists" (F4) and the NFR-9 negative tests. Unit tests of the domain cannot see routing, authorization, EF Core mappings or SQL behaviour.

## Options
1. EF Core InMemory provider. Fast, but it is not SQL: no decimal precision, unique indexes, case-insensitive comparison or concurrency checks.
2. SQLite. A real database, but a different one from production, with different types and behaviour.
3. Testcontainers starts SQL Server 2022 in Docker for the test run; `WebApplicationFactory<Program>` runs the real API in memory against it.

## Decision
Option 3. `TixHubApiFactory` starts one SQL Server container and points `ConnectionStrings:TixHub` at it. The API applies its own migrations at startup, as in production. All test classes share the container through an xUnit collection fixture. Each test creates its own organizer and uses unique data (for example a unique city), so tests do not depend on each other or on their order.

## Consequences
- Tests exercise the same database engine, migrations and authorization as the running system.
- The developer database is never touched.
- Docker must be running to run the integration tests; the first run takes about 20 seconds to start SQL Server.
- Tests share one database, so a test must never assume it is the only one writing data.